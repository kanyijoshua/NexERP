using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Volo.Abp;

namespace ABPmicroservice.Erp.Reporting;

/// <summary>What the report is being rendered for, beyond the figures themselves.</summary>
public sealed class ReportRenderContext
{
    public string CompanyName { get; set; }

    public DateTime PrintedOn { get; set; }
}

/// <summary>
/// The layout language of a report: literal markup with placeholders, repeated sections,
/// conditions and groupings.
/// <para>
/// A user can download a report's layout, edit it and upload it again, and the layout is HTML.
/// Layouts are uploaded by users and rendered on the server, so the vocabulary is deliberately
/// fixed and contains no way to execute anything: a template can place, repeat, test, group,
/// sort and total the report's own values, and nothing else. Every substituted value is
/// HTML-escaped, so the markup is the template author's and the data is only ever data.
/// </para>
/// <list type="bullet">
/// <item>Values: <c>{{Title}}</c>, <c>{{Cell:amount}}</c>, with formatting pipes such as <c>{{Cell:amount|abs|number:0}}</c>.</item>
/// <item>Sections: <c>{{#Rows sort=Cell:amount desc top=10 details}}…{{/Rows}}</c>, <c>{{#Columns}}</c>, <c>{{#Cells}}</c>.</item>
/// <item>Groups: <c>{{#Groups by=Cell:area sort=Sum:amount desc}}{{GroupKey}} {{Sum:amount}}{{#Rows}}…{{/Rows}}{{/Groups}}</c>.</item>
/// <item>Conditions: <c>{{#If Cell:amount &lt; 0 and not IsTotal}}…{{Else}}…{{/If}}</c>, and <c>{{#Unless …}}</c>.</item>
/// <item>Totals: <c>{{Sum:key}}</c>, <c>{{Avg:key}}</c>, <c>{{Min:key}}</c>, <c>{{Max:key}}</c>, <c>{{RowCount}}</c> over the detail rows (rows that are not totals), and <c>{{Total}}</c> of each number column in <c>{{#Columns}}</c>; inside a group, over that group's rows.</item>
/// </list>
/// </summary>
public sealed class ReportTemplate
{
    private const string RootScope = "";
    private const string ColumnsScope = "Columns";
    private const string RowsScope = "Rows";
    private const string CellsScope = "Cells";
    private const string GroupsScope = "Groups";

    /// <summary>A named cell of the current row, e.g. <c>{{Cell:accountNo}}</c>.</summary>
    private const string CellPrefix = "Cell:";

    private static readonly string[] AggregatePrefixes = ["Sum:", "Avg:", "Min:", "Max:"];

    /// <summary>Values and sections a template may use, by the section it appears in.</summary>
    private static readonly Dictionary<string, Vocabulary> Vocabularies = new(StringComparer.OrdinalIgnoreCase)
    {
        [RootScope] = new(["Title", "FromDate", "ToDate", "CompanyName", "PrintedOn", "RowCount"], [ColumnsScope, RowsScope, GroupsScope], Aggregates: true),
        [ColumnsScope] = new(["Key", "Header", "Kind", "ColumnNo", "IsFirst", "IsLast", "Total"], []),
        [RowsScope] = new(["Indent", "RowClass", "RowNo", "IsTotal", "IsItalic", "IsFirst", "IsLast", "IsEven"], [CellsScope], Cells: true),
        [CellsScope] = new(["Key", "Header", "Kind", "Value", "ColumnNo", "IsFirst", "IsLast"], []),
        [GroupsScope] = new(["GroupKey", "GroupNo", "RowCount", "IsFirst", "IsLast"], [ColumnsScope, RowsScope], Aggregates: true),
    };

    private static readonly HashSet<string> Pipes = new(StringComparer.OrdinalIgnoreCase)
    {
        "upper", "lower", "trim", "abs", "negate", "blankzero", "number", "date", "default", "truncate",
    };

    /// <summary>Date patterns are limited to date and time letters, so a pattern can never carry markup.</summary>
    private static readonly Regex DatePattern = new(@"^[dMyHhmst/\-.:, ]{1,30}$", RegexOptions.CultureInvariant);

    private const int MaxTop = 100_000;

    private readonly IReadOnlyList<Node> _nodes;

    private ReportTemplate(IReadOnlyList<Node> nodes)
    {
        _nodes = nodes;
    }

    /// <summary>
    /// Reads a template and checks it. Every name, argument, condition and pipe is checked against
    /// what its section actually offers, so a template that would have rendered blank or wrong is
    /// refused when it is saved instead.
    /// </summary>
    public static ReportTemplate Parse(string text)
    {
        if (text.IsNullOrWhiteSpace())
        {
            throw new BusinessException(ErpErrorCodes.Reports.LayoutTemplateEmpty);
        }

        var root = new Frame(FrameKind.Root, RootScope, RootScope);
        var open = new Stack<Frame>();
        open.Push(root);

        var position = 0;

        while (position < text.Length)
        {
            var start = text.IndexOf("{{", position, StringComparison.Ordinal);
            if (start < 0)
            {
                Append(open.Peek().Nodes, text[position..]);
                break;
            }

            if (start > position)
            {
                Append(open.Peek().Nodes, text[position..start]);
            }

            var end = text.IndexOf("}}", start + 2, StringComparison.Ordinal);
            if (end < 0)
            {
                throw Invalid("UnclosedPlaceholder", text[start..Math.Min(text.Length, start + 20)]);
            }

            var token = text[(start + 2)..end].Trim();
            position = end + 2;

            if (token.Length == 0)
            {
                throw Invalid("EmptyPlaceholder", "{{}}");
            }

            var top = open.Peek();

            if (token[0] == '#')
            {
                var (name, rest) = SplitHead(token[1..]);

                if (IsConditionTag(name))
                {
                    var condition = ParseCondition(rest, top.Scope, token);
                    open.Push(new Frame(FrameKind.Condition, Canonical(name), top.Scope) { Condition = condition, Negate = name.Equals("Unless", StringComparison.OrdinalIgnoreCase) });
                }
                else
                {
                    EnsureSectionExists(top.Scope, name);
                    var args = ParseSectionArgs(name, rest, token);
                    open.Push(new Frame(FrameKind.Section, Canonical(name), Canonical(name)) { Args = args });
                }
            }
            else if (token[0] == '/')
            {
                var name = token[1..].Trim();
                if (open.Count == 1)
                {
                    throw Invalid("UnopenedSection", token);
                }

                var frame = open.Pop();
                if (!string.Equals(frame.Tag, name, StringComparison.OrdinalIgnoreCase))
                {
                    throw Invalid("MismatchedSection", $"{frame.Tag}/{name}");
                }

                open.Peek().Nodes.Add(frame.ToNode());
            }
            else if (token.Equals("Else", StringComparison.OrdinalIgnoreCase))
            {
                if (top.Kind != FrameKind.Condition)
                {
                    throw Invalid("ElseOutsideCondition", token);
                }

                if (top.Else != null)
                {
                    throw Invalid("DuplicateElse", token);
                }

                top.Else = [];
            }
            else
            {
                top.Nodes.Add(ParseValue(token, top.Scope));
            }
        }

        if (open.Count > 1)
        {
            throw Invalid("UnclosedSection", open.Peek().Tag);
        }

        return new ReportTemplate(root.Then);
    }

    /// <summary>Reads a template only to check it, for validation on save.</summary>
    public static void Validate(string text)
    {
        Parse(text);
    }

    public string Render(ReportResult result, ReportRenderContext context)
    {
        Check.NotNull(result, nameof(result));

        var builder = new StringBuilder();
        Render(_nodes, new RootValues(result, context ?? new ReportRenderContext()), builder);

        return builder.ToString();
    }

    private static void Render(IEnumerable<Node> nodes, IScope scope, StringBuilder builder)
    {
        foreach (var node in nodes)
        {
            switch (node)
            {
                case LiteralNode literal:
                    builder.Append(literal.Text);
                    break;

                case ValueNode value:
                    builder.Append(WebUtility.HtmlEncode(ApplyPipes(scope, value) ?? string.Empty));
                    break;

                case SectionNode section:
                    foreach (var child in scope.Section(section.Name, section.Args))
                    {
                        Render(section.Children, child, builder);
                    }

                    break;

                case ConditionNode condition:
                    var holds = condition.Condition.Evaluate(scope) != condition.Negate;
                    Render(holds ? condition.Then : condition.Else, scope, builder);
                    break;
            }
        }
    }

    // ---------- Parsing ----------

    private static bool IsConditionTag(string name) =>
        name.Equals("If", StringComparison.OrdinalIgnoreCase) || name.Equals("Unless", StringComparison.OrdinalIgnoreCase);

    private static string Canonical(string name)
    {
        foreach (var known in new[] { "If", "Unless", ColumnsScope, RowsScope, CellsScope, GroupsScope })
        {
            if (known.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return known;
            }
        }

        return name;
    }

    private static (string Head, string Tail) SplitHead(string token)
    {
        token = token.Trim();
        var space = token.IndexOfAny([' ', '\t', '\r', '\n']);
        return space < 0 ? (token, string.Empty) : (token[..space], token[(space + 1)..].Trim());
    }

    private static void Append(List<Node> nodes, string literal)
    {
        if (literal.Length > 0)
        {
            nodes.Add(new LiteralNode(literal));
        }
    }

    private static ValueNode ParseValue(string token, string scope)
    {
        var parts = token.Split('|');
        var name = parts[0].Trim();
        EnsureValueExists(scope, name);

        var pipes = new List<Pipe>();
        foreach (var raw in parts.Skip(1))
        {
            var text = raw.Trim();
            var colon = text.IndexOf(':');
            var pipeName = (colon < 0 ? text : text[..colon]).Trim();
            var argument = colon < 0 ? null : Unquote(text[(colon + 1)..].Trim());

            if (!Pipes.Contains(pipeName))
            {
                throw Invalid("UnknownPipe", text);
            }

            pipes.Add(ValidatePipe(new Pipe(pipeName.ToLowerInvariant(), argument), text));
        }

        return new ValueNode(name, pipes);
    }

    private static Pipe ValidatePipe(Pipe pipe, string text)
    {
        switch (pipe.Name)
        {
            case "number":
                if (pipe.Argument != null && (!int.TryParse(pipe.Argument, NumberStyles.None, CultureInfo.InvariantCulture, out var decimals) || decimals > 6))
                {
                    throw Invalid("InvalidPipeArgument", text);
                }

                break;

            case "truncate":
                if (!int.TryParse(pipe.Argument, NumberStyles.None, CultureInfo.InvariantCulture, out var length) || length < 1 || length > 10_000)
                {
                    throw Invalid("InvalidPipeArgument", text);
                }

                break;

            case "date":
                if (pipe.Argument != null && !DatePattern.IsMatch(pipe.Argument))
                {
                    throw Invalid("InvalidPipeArgument", text);
                }

                break;

            case "default":
                if (pipe.Argument == null)
                {
                    throw Invalid("InvalidPipeArgument", text);
                }

                break;

            default:
                if (pipe.Argument != null)
                {
                    throw Invalid("InvalidPipeArgument", text);
                }

                break;
        }

        return pipe;
    }

    private static SectionArgs ParseSectionArgs(string section, string rest, string token)
    {
        var args = new SectionArgs();
        if (rest.Length == 0)
        {
            if (section.Equals(GroupsScope, StringComparison.OrdinalIgnoreCase))
            {
                throw Invalid("MissingArgument", token);
            }

            return args;
        }

        foreach (var word in rest.Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = word.IndexOf('=');
            var key = (eq < 0 ? word : word[..eq]).ToLowerInvariant();
            var value = eq < 0 ? null : word[(eq + 1)..];

            switch (section.ToLowerInvariant(), key)
            {
                case ("rows", "sort"):
                    EnsureValueExists(RowsScope, value ?? string.Empty);
                    args.Sort = value;
                    break;
                case ("rows", "details"):
                    args.Only = RowFilter.Details;
                    break;
                case ("rows", "totals"):
                    args.Only = RowFilter.Totals;
                    break;
                case ("rows", "top"):
                case ("groups", "top"):
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var top) || top < 1 || top > MaxTop)
                    {
                        throw Invalid("InvalidArgument", word);
                    }

                    args.Top = top;
                    break;
                case ("rows", "desc"):
                case ("groups", "desc"):
                    args.Descending = true;
                    break;
                case ("groups", "by"):
                    EnsureValueExists(RowsScope, value ?? string.Empty);
                    args.By = value;
                    break;
                case ("groups", "sort"):
                    EnsureValueExists(GroupsScope, value ?? string.Empty);
                    args.Sort = value;
                    break;
                default:
                    throw Invalid("UnknownArgument", word);
            }
        }

        if (section.Equals(GroupsScope, StringComparison.OrdinalIgnoreCase) && args.By == null)
        {
            throw Invalid("MissingArgument", token);
        }

        return args;
    }

    private static readonly string[] Operators = ["=", "==", "!=", "<>", ">", ">=", "<", "<=", "contains", "startswith", "endswith"];

    /// <summary>
    /// <c>[not] operand [operator operand]</c>, joined with <c>and</c> / <c>or</c>; <c>and</c> binds
    /// tighter. An operand is a name of the section, a number, a 'quoted' text, true or false.
    /// </summary>
    private static Condition ParseCondition(string text, string scope, string token)
    {
        var words = Tokenize(text, token);
        if (words.Count == 0)
        {
            throw Invalid("InvalidCondition", token);
        }

        var anyOf = new List<List<Clause>>();
        var allOf = new List<Clause>();
        var i = 0;

        while (true)
        {
            var negate = false;
            if (i < words.Count && words[i].Equals("not", StringComparison.OrdinalIgnoreCase))
            {
                negate = true;
                i++;
            }

            if (i >= words.Count)
            {
                throw Invalid("InvalidCondition", token);
            }

            var left = ParseOperand(words[i++], scope, token);
            string op = null;
            Operand right = null;

            if (i < words.Count && Operators.Contains(words[i], StringComparer.OrdinalIgnoreCase))
            {
                op = words[i++].ToLowerInvariant();
                if (i >= words.Count)
                {
                    throw Invalid("InvalidCondition", token);
                }

                right = ParseOperand(words[i++], scope, token);
            }

            allOf.Add(new Clause(negate, left, op, right));

            if (i >= words.Count)
            {
                break;
            }

            var joiner = words[i++];
            if (joiner.Equals("or", StringComparison.OrdinalIgnoreCase))
            {
                anyOf.Add(allOf);
                allOf = [];
            }
            else if (!joiner.Equals("and", StringComparison.OrdinalIgnoreCase))
            {
                throw Invalid("InvalidCondition", token);
            }
        }

        anyOf.Add(allOf);
        return new Condition(anyOf);
    }

    private static Operand ParseOperand(string word, string scope, string token)
    {
        if (word.Length >= 2 && (word[0] == '\'' || word[0] == '"') && word[^1] == word[0])
        {
            return Operand.Literal(word[1..^1]);
        }

        if (decimal.TryParse(word, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
        {
            return Operand.Literal(number);
        }

        if (word.Equals("true", StringComparison.OrdinalIgnoreCase) || word.Equals("false", StringComparison.OrdinalIgnoreCase))
        {
            return Operand.Literal(word.Equals("true", StringComparison.OrdinalIgnoreCase));
        }

        if (Operators.Contains(word, StringComparer.OrdinalIgnoreCase))
        {
            throw Invalid("InvalidCondition", token);
        }

        EnsureValueExists(scope, word);
        return Operand.Name(word);
    }

    /// <summary>Splits on spaces, keeping 'quoted text' together and setting operators apart.</summary>
    private static List<string> Tokenize(string text, string token)
    {
        var words = new List<string>();
        var i = 0;

        while (i < text.Length)
        {
            var c = text[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            if (c == '\'' || c == '"')
            {
                var close = text.IndexOf(c, i + 1);
                if (close < 0)
                {
                    throw Invalid("InvalidCondition", token);
                }

                words.Add(text[i..(close + 1)]);
                i = close + 1;
                continue;
            }

            if (c is '=' or '!' or '<' or '>')
            {
                var two = i + 1 < text.Length ? text.Substring(i, 2) : null;
                var op = two is "==" or "!=" or "<>" or ">=" or "<=" ? two : c.ToString();
                words.Add(op);
                i += op.Length;
                continue;
            }

            var startWord = i;
            while (i < text.Length && !char.IsWhiteSpace(text[i]) && text[i] is not ('=' or '!' or '<' or '>' or '\'' or '"'))
            {
                i++;
            }

            words.Add(text[startWord..i]);
        }

        return words;
    }

    private static string Unquote(string text)
    {
        return text.Length >= 2 && (text[0] == '\'' || text[0] == '"') && text[^1] == text[0] ? text[1..^1] : text;
    }

    private static void EnsureSectionExists(string scope, string name)
    {
        if (!Vocabularies.TryGetValue(scope, out var vocabulary) || !vocabulary.Sections.Contains(name))
        {
            throw Invalid("UnknownSection", name);
        }
    }

    private static void EnsureValueExists(string scope, string name)
    {
        if (!Vocabularies.TryGetValue(scope, out var vocabulary))
        {
            throw Invalid("UnknownValue", name);
        }

        // A named cell or a total can be any of the report's own column keys, which differ per
        // report, so it is accepted here and resolves to nothing if that column is not in this report.
        if (vocabulary.Cells && name.StartsWith(CellPrefix, StringComparison.OrdinalIgnoreCase) && name.Length > CellPrefix.Length)
        {
            return;
        }

        if (vocabulary.Aggregates && AggregateOf(name) != null)
        {
            return;
        }

        if (!vocabulary.Values.Contains(name))
        {
            throw Invalid("UnknownValue", name);
        }
    }

    private static string AggregateOf(string name)
    {
        var prefix = AggregatePrefixes.FirstOrDefault(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase));
        return prefix != null && name.Length > prefix.Length ? prefix : null;
    }

    private static BusinessException Invalid(string reason, string token)
    {
        return new BusinessException(ErpErrorCodes.Reports.LayoutTemplateNotValid)
            .WithData("reason", reason)
            .WithData("token", token);
    }

    // ---------- Values ----------

    /// <summary>Formats one value the way its column says it should read.</summary>
    internal static string Format(object value, ReportColumnKind? kind)
    {
        if (value == null)
        {
            return string.Empty;
        }

        return value switch
        {
            bool flag => flag ? "true" : "false",
            IFormattable number when kind == ReportColumnKind.Number && ToNumber(number) != null => number.ToString("N2", CultureInfo.CurrentCulture),
            DateTime date when kind == ReportColumnKind.Date || kind == null => date.ToString("d", CultureInfo.CurrentCulture),
            int whole => whole.ToString(CultureInfo.InvariantCulture),
            _ => value.ToString(),
        };
    }

    internal static string Format(object value, ReportColumnKind kind) => Format(value, (ReportColumnKind?)kind);

    private static string ApplyPipes(IScope scope, ValueNode node)
    {
        var (raw, kind) = scope.Resolve(node.Name);
        string text = null;

        foreach (var pipe in node.Pipes)
        {
            switch (pipe.Name)
            {
                case "abs" when text == null && ToNumber(raw) is decimal a:
                    raw = Math.Abs(a);
                    break;
                case "negate" when text == null && ToNumber(raw) is decimal n:
                    raw = -n;
                    break;
                case "blankzero" when text == null && ToNumber(raw) is decimal z:
                    if (z == 0m)
                    {
                        text = string.Empty;
                    }

                    break;
                case "number" when text == null && ToNumber(raw) is decimal d:
                    var decimals = pipe.Argument == null ? 2 : int.Parse(pipe.Argument, CultureInfo.InvariantCulture);
                    text = d.ToString("N" + decimals, CultureInfo.CurrentCulture);
                    break;
                case "date" when text == null && raw is DateTime date:
                    text = date.ToString(pipe.Argument ?? "d", CultureInfo.CurrentCulture);
                    break;
                case "upper":
                    text = (text ?? Format(raw, kind)).ToUpper(CultureInfo.CurrentCulture);
                    break;
                case "lower":
                    text = (text ?? Format(raw, kind)).ToLower(CultureInfo.CurrentCulture);
                    break;
                case "trim":
                    text = (text ?? Format(raw, kind)).Trim();
                    break;
                case "truncate":
                    text ??= Format(raw, kind);
                    var max = int.Parse(pipe.Argument, CultureInfo.InvariantCulture);
                    if (text.Length > max)
                    {
                        text = text[..max] + "…";
                    }

                    break;
                case "default":
                    text ??= Format(raw, kind);
                    if (text.IsNullOrWhiteSpace())
                    {
                        text = pipe.Argument;
                    }

                    break;
            }
        }

        return text ?? Format(raw, kind);
    }

    internal static decimal? ToNumber(object value)
    {
        return value switch
        {
            null => null,
            decimal d => d,
            int i => i,
            long l => l,
            double db when !double.IsNaN(db) && !double.IsInfinity(db) => (decimal)db,
            float f when !float.IsNaN(f) && !float.IsInfinity(f) => (decimal)f,
            short s => s,
            string text when decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => null,
        };
    }

    private static bool IsTruthy(object value)
    {
        return value switch
        {
            null => false,
            bool flag => flag,
            string text => !text.IsNullOrWhiteSpace(),
            _ => ToNumber(value) is not decimal number || number != 0m,
        };
    }

    private static int CompareValues(object left, object right)
    {
        if (left == null || right == null)
        {
            return left == null ? (right == null ? 0 : -1) : 1;
        }

        if (ToNumber(left) is decimal a && ToNumber(right) is decimal b)
        {
            return a.CompareTo(b);
        }

        if (left is DateTime x && right is DateTime y)
        {
            return x.CompareTo(y);
        }

        return string.Compare(Convert.ToString(left, CultureInfo.InvariantCulture), Convert.ToString(right, CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase);
    }

    private static decimal? Aggregate(string name, IReadOnlyList<ReportRow> rows, ReportResult result)
    {
        var prefix = AggregateOf(name);
        var key = name[prefix.Length..];
        var column = result.Columns.FirstOrDefault(c => string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase));
        if (column == null)
        {
            return null;
        }

        var numbers = rows.Select(r => ToNumber(r.Values.GetOrDefault(column.Key))).Where(n => n.HasValue).Select(n => n.Value).ToList();
        if (numbers.Count == 0)
        {
            return prefix.Equals("Sum:", StringComparison.OrdinalIgnoreCase) ? 0m : null;
        }

        return prefix.ToLowerInvariant() switch
        {
            "sum:" => numbers.Sum(),
            "avg:" => numbers.Average(),
            "min:" => numbers.Min(),
            _ => numbers.Max(),
        };
    }

    // ---------- Model ----------

    private sealed record Vocabulary(IReadOnlyCollection<string> ValueNames, IReadOnlyCollection<string> SectionNames, bool Aggregates = false, bool Cells = false)
    {
        public HashSet<string> Values { get; } = new(ValueNames, StringComparer.OrdinalIgnoreCase);

        public HashSet<string> Sections { get; } = new(SectionNames, StringComparer.OrdinalIgnoreCase);
    }

    private enum FrameKind
    {
        Root,
        Section,
        Condition,
    }

    private sealed class Frame
    {
        public Frame(FrameKind kind, string tag, string scope)
        {
            Kind = kind;
            Tag = tag;
            Scope = scope;
        }

        public FrameKind Kind { get; }
        public string Tag { get; }
        public string Scope { get; }
        public List<Node> Then { get; } = [];
        public List<Node> Else { get; set; }
        public List<Node> Nodes => Else ?? Then;
        public SectionArgs Args { get; init; }
        public Condition Condition { get; init; }
        public bool Negate { get; init; }

        public Node ToNode() =>
            Kind == FrameKind.Condition
                ? new ConditionNode(Condition, Negate, Then, Else ?? [])
                : new SectionNode(Tag, Args ?? new SectionArgs(), Then);
    }

    private abstract record Node;

    private sealed record LiteralNode(string Text) : Node;

    private sealed record ValueNode(string Name, IReadOnlyList<Pipe> Pipes) : Node;

    private sealed record SectionNode(string Name, SectionArgs Args, IReadOnlyList<Node> Children) : Node;

    private sealed record ConditionNode(Condition Condition, bool Negate, IReadOnlyList<Node> Then, IReadOnlyList<Node> Else) : Node;

    private sealed record Pipe(string Name, string Argument);

    private enum RowFilter
    {
        All,
        Details,
        Totals,
    }

    private sealed class SectionArgs
    {
        public string Sort { get; set; }
        public bool Descending { get; set; }
        public int? Top { get; set; }
        public RowFilter Only { get; set; }
        public string By { get; set; }
    }

    private sealed class Operand
    {
        private Operand(string name, object value)
        {
            NameValue = name;
            LiteralValue = value;
        }

        public string NameValue { get; }
        public object LiteralValue { get; }

        public static Operand Name(string name) => new(name, null);

        public static Operand Literal(object value) => new(null, value);

        public object Resolve(IScope scope) => NameValue == null ? LiteralValue : scope.Resolve(NameValue).Raw;
    }

    private sealed record Clause(bool Negate, Operand Left, string Operator, Operand Right)
    {
        public bool Evaluate(IScope scope)
        {
            var left = Left.Resolve(scope);
            bool result;

            if (Operator == null)
            {
                result = IsTruthy(left);
            }
            else
            {
                var right = Right.Resolve(scope);
                result = Operator switch
                {
                    "=" or "==" => CompareValues(left, right) == 0,
                    "!=" or "<>" => CompareValues(left, right) != 0,
                    ">" => CompareValues(left, right) > 0,
                    ">=" => CompareValues(left, right) >= 0,
                    "<" => CompareValues(left, right) < 0,
                    "<=" => CompareValues(left, right) <= 0,
                    "contains" => Text(left).Contains(Text(right), StringComparison.OrdinalIgnoreCase),
                    "startswith" => Text(left).StartsWith(Text(right), StringComparison.OrdinalIgnoreCase),
                    "endswith" => Text(left).EndsWith(Text(right), StringComparison.OrdinalIgnoreCase),
                    _ => false,
                };
            }

            return result != Negate;
        }

        private static string Text(object value) => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private sealed record Condition(IReadOnlyList<List<Clause>> AnyOf)
    {
        public bool Evaluate(IScope scope) => AnyOf.Any(all => all.All(c => c.Evaluate(scope)));
    }

    // ---------- Scopes ----------

    /// <summary>One level of the template's data: what a placeholder resolves against.</summary>
    private interface IScope
    {
        (object Raw, ReportColumnKind? Kind) Resolve(string name);

        IEnumerable<IScope> Section(string name, SectionArgs args);
    }

    /// <summary>The rows of a section, filtered, sorted and cut as its arguments say.</summary>
    private static IEnumerable<IScope> RowsOf(ReportResult result, IEnumerable<ReportRow> source, SectionArgs args)
    {
        var rows = args.Only switch
        {
            RowFilter.Details => source.Where(r => !r.Bold),
            RowFilter.Totals => source.Where(r => r.Bold),
            _ => source,
        };

        var list = rows.ToList();

        if (args.Sort != null)
        {
            var keyed = list.Select(r => (Row: r, Key: new RowValues(result, r, 0, 1).Resolve(args.Sort).Raw)).ToList();
            var comparer = Comparer<object>.Create(CompareValues);
            list = (args.Descending ? keyed.OrderByDescending(k => k.Key, comparer) : keyed.OrderBy(k => k.Key, comparer)).Select(k => k.Row).ToList();
        }
        else if (args.Descending)
        {
            list.Reverse();
        }

        if (args.Top.HasValue)
        {
            list = list.Take(args.Top.Value).ToList();
        }

        return list.Select((r, i) => (IScope)new RowValues(result, r, i, list.Count));
    }

    private static (object Raw, ReportColumnKind? Kind) Flag(bool value) => (value, null);

    private sealed class RootValues : IScope
    {
        private readonly ReportResult _result;
        private readonly ReportRenderContext _context;
        private readonly List<ReportRow> _details;

        public RootValues(ReportResult result, ReportRenderContext context)
        {
            _result = result;
            _context = context;
            _details = result.Rows.Where(r => !r.Bold).ToList();
        }

        public (object Raw, ReportColumnKind? Kind) Resolve(string name)
        {
            if (AggregateOf(name) != null)
            {
                return (Aggregate(name, _details, _result), ReportColumnKind.Number);
            }

            return name.ToLowerInvariant() switch
            {
                "title" => (_result.Title, null),
                "fromdate" => (_result.FromDate, ReportColumnKind.Date),
                "todate" => (_result.ToDate, ReportColumnKind.Date),
                "companyname" => (_context.CompanyName, null),
                "printedon" => ((_context.PrintedOn == default ? DateTime.Now : _context.PrintedOn).ToString("g", CultureInfo.CurrentCulture), null),
                "rowcount" => (_details.Count, null),
                _ => (null, null),
            };
        }

        public IEnumerable<IScope> Section(string name, SectionArgs args)
        {
            switch (name.ToLowerInvariant())
            {
                case "columns":
                    return _result.Columns.Select((c, i) => (IScope)new ColumnValues(c, i, _result.Columns.Count, _details));
                case "rows":
                    return RowsOf(_result, _result.Rows, args);
                case "groups":
                    return GroupsOf(args);
                default:
                    return [];
            }
        }

        /// <summary>The detail rows split by the value of <c>by</c>, in the order the groups first appear.</summary>
        private IEnumerable<IScope> GroupsOf(SectionArgs args)
        {
            var groups = new List<(object Key, ReportColumnKind? Kind, List<ReportRow> Rows)>();
            var index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (var row in _details)
            {
                var (key, kind) = new RowValues(_result, row, 0, 1).Resolve(args.By);
                var identity = Format(key, kind);

                if (!index.TryGetValue(identity, out var at))
                {
                    at = groups.Count;
                    index[identity] = at;
                    groups.Add((key, kind, []));
                }

                groups[at].Rows.Add(row);
            }

            var scopes = groups.Select(g => new GroupValues(_result, g.Key, g.Kind, g.Rows)).ToList();

            if (args.Sort != null)
            {
                var comparer = Comparer<object>.Create(CompareValues);
                scopes = (args.Descending
                    ? scopes.OrderByDescending(s => s.Resolve(args.Sort).Raw, comparer)
                    : scopes.OrderBy(s => s.Resolve(args.Sort).Raw, comparer)).ToList();
            }
            else if (args.Descending)
            {
                scopes.Reverse();
            }

            if (args.Top.HasValue)
            {
                scopes = scopes.Take(args.Top.Value).ToList();
            }

            for (var i = 0; i < scopes.Count; i++)
            {
                scopes[i].Place(i, scopes.Count);
            }

            return scopes;
        }
    }

    private sealed class GroupValues : IScope
    {
        private readonly ReportResult _result;
        private readonly object _key;
        private readonly ReportColumnKind? _kind;
        private readonly List<ReportRow> _rows;
        private int _index;
        private int _count = 1;

        public GroupValues(ReportResult result, object key, ReportColumnKind? kind, List<ReportRow> rows)
        {
            _result = result;
            _key = key;
            _kind = kind;
            _rows = rows;
        }

        public void Place(int index, int count)
        {
            _index = index;
            _count = count;
        }

        public (object Raw, ReportColumnKind? Kind) Resolve(string name)
        {
            if (AggregateOf(name) != null)
            {
                return (Aggregate(name, _rows, _result), ReportColumnKind.Number);
            }

            return name.ToLowerInvariant() switch
            {
                "groupkey" => (_key, _kind),
                "groupno" => (_index + 1, null),
                "rowcount" => (_rows.Count, null),
                "isfirst" => Flag(_index == 0),
                "islast" => Flag(_index == _count - 1),
                _ => (null, null),
            };
        }

        public IEnumerable<IScope> Section(string name, SectionArgs args) =>
            name.ToLowerInvariant() switch
            {
                "rows" => RowsOf(_result, _rows, args),
                "columns" => _result.Columns.Select((c, i) => (IScope)new ColumnValues(c, i, _result.Columns.Count, _rows)),
                _ => [],
            };
    }

    private sealed class ColumnValues : IScope
    {
        private readonly ReportColumnDefinition _column;
        private readonly int _index;
        private readonly int _count;
        private readonly IReadOnlyList<ReportRow> _rows;

        public ColumnValues(ReportColumnDefinition column, int index, int count, IReadOnlyList<ReportRow> rows)
        {
            _column = column;
            _index = index;
            _count = count;
            _rows = rows;
        }

        /// <summary>The sum of a number column over the rows in scope; other columns have no total.</summary>
        private decimal? Total() =>
            _column.Kind == ReportColumnKind.Number
                ? _rows.Select(r => ToNumber(r.Values.GetOrDefault(_column.Key))).Where(n => n.HasValue).Sum(n => n.Value)
                : null;

        public (object Raw, ReportColumnKind? Kind) Resolve(string name)
        {
            return name.ToLowerInvariant() switch
            {
                "key" => (_column.Key, null),
                "header" => (_column.Header, null),
                "kind" => (_column.Kind.ToString().ToLowerInvariant(), null),
                "columnno" => (_index + 1, null),
                "isfirst" => Flag(_index == 0),
                "islast" => Flag(_index == _count - 1),
                "total" => (Total(), ReportColumnKind.Number),
                _ => (null, null),
            };
        }

        public IEnumerable<IScope> Section(string name, SectionArgs args) => [];
    }

    private sealed class RowValues : IScope
    {
        private readonly ReportResult _result;
        private readonly ReportRow _row;
        private readonly int _index;
        private readonly int _count;

        public RowValues(ReportResult result, ReportRow row, int index, int count)
        {
            _result = result;
            _row = row;
            _index = index;
            _count = count;
        }

        public (object Raw, ReportColumnKind? Kind) Resolve(string name)
        {
            if (name.StartsWith(CellPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var key = name[CellPrefix.Length..];
                var column = _result.Columns.FirstOrDefault(c => string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase));

                return column == null ? (null, null) : (_row.Values.GetOrDefault(column.Key), column.Kind);
            }

            return name.ToLowerInvariant() switch
            {
                "indent" => (_row.Indentation, null),
                // Presentation flags become class names so the styling stays in the template.
                "rowclass" => (string.Join(' ', new[] { _row.Bold ? "total" : null, _row.Italic ? "reversed" : null }.Where(c => c != null)), null),
                "rowno" => (_index + 1, null),
                "istotal" => Flag(_row.Bold),
                "isitalic" => Flag(_row.Italic),
                "isfirst" => Flag(_index == 0),
                "islast" => Flag(_index == _count - 1),
                "iseven" => Flag((_index + 1) % 2 == 0),
                _ => (null, null),
            };
        }

        public IEnumerable<IScope> Section(string name, SectionArgs args)
        {
            return name.Equals(CellsScope, StringComparison.OrdinalIgnoreCase)
                ? _result.Columns.Select((c, i) => (IScope)new CellValues(c, _row.Values.GetOrDefault(c.Key), i, _result.Columns.Count))
                : [];
        }
    }

    private sealed class CellValues : IScope
    {
        private readonly ReportColumnDefinition _column;
        private readonly object _value;
        private readonly int _index;
        private readonly int _count;

        public CellValues(ReportColumnDefinition column, object value, int index, int count)
        {
            _column = column;
            _value = value;
            _index = index;
            _count = count;
        }

        public (object Raw, ReportColumnKind? Kind) Resolve(string name)
        {
            return name.ToLowerInvariant() switch
            {
                "key" => (_column.Key, null),
                "header" => (_column.Header, null),
                "kind" => (_column.Kind.ToString().ToLowerInvariant(), null),
                "value" => (_value, _column.Kind),
                "columnno" => (_index + 1, null),
                "isfirst" => Flag(_index == 0),
                "islast" => Flag(_index == _count - 1),
                _ => (null, null),
            };
        }

        public IEnumerable<IScope> Section(string name, SectionArgs args) => [];
    }
}

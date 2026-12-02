using System;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace ABPmicroservice.Erp.Reporting;

public class ReportTemplate_Tests
{
    private static ReportResult SampleResult()
    {
        var result = new ReportResult
        {
            Title = "Trial Balance",
            FromDate = new DateTime(2026, 1, 1),
            ToDate = new DateTime(2026, 12, 31),
        };

        result.Columns.Add(new ReportColumnDefinition("accountNo", "Account", ReportColumnKind.Text));
        result.Columns.Add(new ReportColumnDefinition("amount", "Amount"));

        var row = result.AddRow();
        row.Values["accountNo"] = "1010";
        row.Values["amount"] = 1234.5m;
        row.Indentation = 2;

        var total = result.AddRow();
        total.Values["accountNo"] = "";
        total.Values["amount"] = 1234.5m;
        total.Bold = true;

        return result;
    }

    private static string Render(string template)
    {
        return ReportTemplate.Parse(template).Render(SampleResult(), new ReportRenderContext { CompanyName = "CRONUS" });
    }

    [Fact]
    public void Puts_The_Reports_Own_Values_In_Place()
    {
        var html = Render("<h1>{{Title}}</h1><p>{{CompanyName}}</p>");

        html.ShouldBe("<h1>Trial Balance</h1><p>CRONUS</p>");
    }

    [Fact]
    public void Repeats_A_Section_Once_Per_Column()
    {
        Render("{{#Columns}}<th>{{Header}}</th>{{/Columns}}").ShouldBe("<th>Account</th><th>Amount</th>");
    }

    [Fact]
    public void Repeats_A_Row_Section_Over_Every_Cell_In_Column_Order()
    {
        var html = Render("{{#Rows}}|{{#Cells}}{{Value}};{{/Cells}}{{/Rows}}");

        html.ShouldBe("|1010;1,234.50;|;1,234.50;");
    }

    /// <summary>A named cell is what lets a layout put one figure somewhere of its own.</summary>
    [Fact]
    public void Reads_One_Named_Cell_Of_A_Row()
    {
        Render("{{#Rows}}[{{Cell:accountNo}}]{{/Rows}}").ShouldBe("[1010][]");
    }

    [Fact]
    public void A_Named_Cell_Of_A_Column_This_Report_Does_Not_Have_Is_Blank()
    {
        Render("{{#Rows}}[{{Cell:notAColumn}}]{{/Rows}}").ShouldBe("[][]");
    }

    [Fact]
    public void Numbers_And_Dates_Are_Formatted_And_Text_Is_Left_Alone()
    {
        Render("{{#Rows}}{{#Cells}}{{Value}}|{{/Cells}}{{/Rows}}").ShouldContain("1,234.50");
        Render("{{FromDate}}").ShouldBe(new DateTime(2026, 1, 1).ToString("d"));
    }

    /// <summary>Bold and italic reach the layout as class names so the styling stays in it.</summary>
    [Fact]
    public void Offers_The_Rows_Formatting_As_Class_Names()
    {
        Render("{{#Rows}}<tr class=\"{{RowClass}}\" data-indent=\"{{Indent}}\">{{/Rows}}")
            .ShouldBe("<tr class=\"\" data-indent=\"2\"><tr class=\"total\" data-indent=\"0\">");
    }

    /// <summary>
    /// The markup is the layout author's and the data is only ever data, so a value that looks
    /// like markup is shown, not run.
    /// </summary>
    [Fact]
    public void Escapes_Every_Value_It_Substitutes()
    {
        var result = SampleResult();
        result.Title = "<script>alert(1)</script>";

        var html = ReportTemplate.Parse("{{Title}}").Render(result, new ReportRenderContext());

        html.ShouldBe("&lt;script&gt;alert(1)&lt;/script&gt;");
    }

    [Fact]
    public void Refuses_An_Empty_Layout()
    {
        Should.Throw<BusinessException>(() => ReportTemplate.Parse("   "))
            .Code.ShouldBe(ErpErrorCodes.Reports.LayoutTemplateEmpty);
    }

    [Theory]
    [InlineData("{{Title")]
    [InlineData("{{}}")]
    [InlineData("{{Nonsense}}")]
    [InlineData("{{#Nonsense}}x{{/Nonsense}}")]
    [InlineData("{{#Rows}}x")]
    [InlineData("{{#Rows}}x{{/Columns}}")]
    [InlineData("{{/Rows}}")]
    [InlineData("{{#Columns}}{{Value}}{{/Columns}}")]
    [InlineData("{{Header}}")]
    [InlineData("{{#If}}x{{/If}}")]
    [InlineData("{{#If Nonsense}}x{{/If}}")]
    [InlineData("{{#If IsTotal}}x{{/If}}")]
    [InlineData("{{#If Title = }}x{{/If}}")]
    [InlineData("{{#If Title 'x'}}x{{/If}}")]
    [InlineData("{{#If Title = 'x}}x{{/If}}")]
    [InlineData("{{Else}}")]
    [InlineData("{{#Rows}}{{#If IsTotal}}a{{Else}}b{{Else}}c{{/If}}{{/Rows}}")]
    [InlineData("{{#If Title}}x{{/Unless}}")]
    [InlineData("{{Title|explode}}")]
    [InlineData("{{Title|number:9}}")]
    [InlineData("{{Title|upper:x}}")]
    [InlineData("{{Title|truncate}}")]
    [InlineData("{{FromDate|date:<b>}}")]
    [InlineData("{{#Groups}}x{{/Groups}}")]
    [InlineData("{{#Groups by=Nonsense}}x{{/Groups}}")]
    [InlineData("{{#Groups by=Cell:area sort=Cell:area}}x{{/Groups}}")]
    [InlineData("{{#Rows sort=Header}}x{{/Rows}}")]
    [InlineData("{{#Rows top=0}}x{{/Rows}}")]
    [InlineData("{{#Columns desc}}x{{/Columns}}")]
    [InlineData("{{#Rows}}{{GroupKey}}{{/Rows}}")]
    [InlineData("{{#Rows}}{{Sum:amount}}{{/Rows}}")]
    [InlineData("{{#Rows}}{{#Groups by=Cell:area}}x{{/Groups}}{{/Rows}}")]
    public void Refuses_A_Layout_That_Would_Not_Render(string template)
    {
        Should.Throw<BusinessException>(() => ReportTemplate.Parse(template))
            .Code.ShouldBe(ErpErrorCodes.Reports.LayoutTemplateNotValid);
    }

    private static string RenderRegions(string template)
    {
        var result = new ReportResult { Title = "Sales by Area", FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 12, 31) };
        result.Columns.Add(new ReportColumnDefinition("area", "Area", ReportColumnKind.Text));
        result.Columns.Add(new ReportColumnDefinition("amount", "Amount"));

        foreach (var (area, amount) in new[] { ("North", 10m), ("South", 5m), ("North", 20m) })
        {
            var row = result.AddRow();
            row.Values["area"] = area;
            row.Values["amount"] = amount;
        }

        var total = result.AddRow();
        total.Values["area"] = "";
        total.Values["amount"] = 35m;
        total.Bold = true;

        return ReportTemplate.Parse(template).Render(result, new ReportRenderContext { CompanyName = "CRONUS" });
    }

    [Fact]
    public void A_Condition_Chooses_Between_Its_Branches()
    {
        Render("{{#Rows}}{{#If IsTotal}}T{{Else}}D{{/If}}{{/Rows}}").ShouldBe("DT");
        Render("{{#Rows}}{{#Unless Cell:accountNo = ''}}[{{Cell:accountNo}}]{{/Unless}}{{/Rows}}").ShouldBe("[1010]");
        Render("{{#If Title contains 'balance'}}yes{{/If}}").ShouldBe("yes");
    }

    [Fact]
    public void Conditions_Compare_Numbers_And_Combine_With_And_Or_Not()
    {
        Render("{{#Rows}}{{#If Cell:amount > 1000 and not IsTotal}}big{{/If}}{{/Rows}}").ShouldBe("big");
        Render("{{#Rows}}{{#If Cell:amount < 0 or IsTotal}}x{{Else}}-{{/If}}{{/Rows}}").ShouldBe("-x");
        Render("{{#Rows}}{{#If Indent >= 2}}deep{{/If}}{{/Rows}}").ShouldBe("deep");
    }

    [Fact]
    public void Totals_Count_And_Sum_The_Detail_Rows_Only()
    {
        RenderRegions("{{RowCount}}|{{Sum:amount|number:0}}|{{Avg:amount|number:0}}|{{Min:amount|number:0}}|{{Max:amount|number:0}}")
            .ShouldBe("3|35|12|5|20");
        RenderRegions("[{{Sum:nothing}}]").ShouldBe("[]");
    }

    [Fact]
    public void Groups_Split_The_Detail_Rows_And_Total_Each_Group()
    {
        RenderRegions("{{#Groups by=Cell:area}}[{{GroupNo}}:{{GroupKey}}:{{RowCount}}:{{Sum:amount|number:0}}]{{/Groups}}")
            .ShouldBe("[1:North:2:30][2:South:1:5]");

        RenderRegions("{{#Groups by=Cell:area sort=Sum:amount}}{{GroupKey}};{{/Groups}}").ShouldBe("South;North;");
        RenderRegions("{{#Groups by=Cell:area sort=GroupKey desc top=1}}{{GroupKey}}{{/Groups}}").ShouldBe("South");
    }

    [Fact]
    public void Columns_Total_The_Number_Columns_Overall_And_Per_Group()
    {
        RenderRegions("{{#Columns}}[{{Total|number:0}}]{{/Columns}}").ShouldBe("[][35]");
        RenderRegions("{{#Groups by=Cell:area}}{{#Columns}}{{#If IsLast}}{{Total|number:0}};{{/If}}{{/Columns}}{{/Groups}}").ShouldBe("30;5;");
    }

    [Fact]
    public void A_Group_Repeats_Its_Own_Rows_In_The_Order_Asked()
    {
        RenderRegions("{{#Groups by=Cell:area}}{{GroupKey}}({{#Rows sort=Cell:amount desc}}{{Cell:amount|number:0}}{{#Unless IsLast}},{{/Unless}}{{/Rows}}){{/Groups}}")
            .ShouldBe("North(20,10)South(5)");
    }

    [Fact]
    public void Rows_Can_Be_Filtered_Sorted_And_Cut()
    {
        RenderRegions("{{#Rows details sort=Cell:amount desc top=2}}{{RowNo}}={{Cell:amount|number:0}};{{/Rows}}").ShouldBe("1=20;2=10;");
        RenderRegions("{{#Rows totals}}{{Cell:amount|number:0}}{{/Rows}}").ShouldBe("35");
        RenderRegions("{{#Rows}}{{#If IsEven}}e{{Else}}o{{/If}}{{/Rows}}").ShouldBe("oeoe");
    }

    [Fact]
    public void Pipes_Format_A_Value_And_The_Result_Is_Still_Escaped()
    {
        Render("{{Title|upper}}").ShouldBe("TRIAL BALANCE");
        Render("{{FromDate|date:yyyy-MM-dd}}").ShouldBe("2026-01-01");
        Render("{{#Rows totals}}{{Cell:amount|negate|number:1}}{{/Rows}}").ShouldBe("-1,234.5");
        Render("{{#Rows}}[{{Cell:accountNo|default:'<none>'}}]{{/Rows}}").ShouldBe("[1010][&lt;none&gt;]");
        Render("{{Title|truncate:5}}").ShouldBe("Trial…");
        RenderRegions("{{#Rows}}{{#Cells}}{{#If IsFirst}}{{Value|lower}}{{/If}}{{/Cells}};{{/Rows}}").ShouldBe("north;south;north;;");
    }

    [Fact]
    public void Blank_Zero_Leaves_Zero_Amounts_Out()
    {
        var result = new ReportResult { Title = "T" };
        result.Columns.Add(new ReportColumnDefinition("amount", "Amount"));
        result.AddRow().Values["amount"] = 0m;
        result.AddRow().Values["amount"] = 2m;

        ReportTemplate.Parse("{{#Rows}}[{{Cell:amount|blankzero}}]{{/Rows}}").Render(result, null).ShouldBe("[][2.00]");
    }

    /// <summary>The built-in layout is what a user starts from, so it has to be valid itself.</summary>
    [Fact]
    public void The_Built_In_Layout_Renders()
    {
        var html = Render(ReportLayoutTemplates.BuiltIn);

        html.ShouldContain("<title>Trial Balance</title>");
        html.ShouldContain("CRONUS");
        html.ShouldContain("<th>Account</th>");
        html.ShouldContain("1,234.50");
        html.ShouldContain("class=\"total indent-0\"");
    }
}

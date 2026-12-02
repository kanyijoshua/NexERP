using System;
using System.Threading.Tasks;
using ABPmicroservice.Erp.Companies;
using ABPmicroservice.Erp.Finance;
using ABPmicroservice.Erp.FixedAssets;
using ABPmicroservice.Erp.HumanResources;
using ABPmicroservice.Erp.Inventory;
using ABPmicroservice.Erp.Pricing;
using ABPmicroservice.Erp.Projects;
using ABPmicroservice.Erp.Purchasing;
using ABPmicroservice.Erp.Sales;
using Volo.Abp.Domain.Repositories;

namespace ABPmicroservice.Erp.EntityFrameworkCore;

/// <summary>
/// The demonstration company's reference and master data: units of measure, item categories,
/// shipment methods, reason codes, post codes, price groups, the HR and fixed asset code tables,
/// and (in the default company only) salespeople, locations, customers, vendors, items and
/// resources. Every row is added by its key when it is missing, so a database seeded before
/// these rows existed gets them on the next run and nothing a user changed is overwritten.
/// </summary>
public partial class ErpDataSeederContributor
{
    private async Task SeedReferenceDataAsync()
    {
        foreach (var (code, description) in new[]
        {
            ("PCS", "Piece"),
            ("SET", "Set"),
            ("PACK", "Pack"),
            ("KG", "Kilogram"),
            ("L", "Litre"),
            ("M", "Metre"),
            ("CAN", "Can"),
            ("HOUR", "Hour"),
            ("DAY", "Day"),
        })
        {
            if (!await Repo<UnitOfMeasure>().AnyAsync(u => u.Code == code))
            {
                await Repo<UnitOfMeasure>().InsertAsync(new UnitOfMeasure(NewId(), code, description), autoSave: true);
            }
        }

        var furniture = await EnsureItemCategoryAsync("FURNITURE", "Office Furniture", null);
        await EnsureItemCategoryAsync("DESK", "Office Desks", furniture);
        await EnsureItemCategoryAsync("CHAIR", "Office Seating", furniture);
        await EnsureItemCategoryAsync("TABLE", "Office Tables", furniture);
        await EnsureItemCategoryAsync("LIGHTING", "Office Lighting", null);
        await EnsureItemCategoryAsync("SUPPLIES", "Office Supplies", null);
        await EnsureItemCategoryAsync("MISC", "Miscellaneous", null);

        await EnsureCodeAsync("EXW", id => new ShipmentMethod(id, "EXW", "Ex works"));
        await EnsureCodeAsync("FCA", id => new ShipmentMethod(id, "FCA", "Free carrier"));
        await EnsureCodeAsync("FOB", id => new ShipmentMethod(id, "FOB", "Free on board"));
        await EnsureCodeAsync("CFR", id => new ShipmentMethod(id, "CFR", "Cost and freight"));
        await EnsureCodeAsync("CIF", id => new ShipmentMethod(id, "CIF", "Cost, insurance and freight"));
        await EnsureCodeAsync("DAP", id => new ShipmentMethod(id, "DAP", "Delivered at place"));
        await EnsureCodeAsync("DDP", id => new ShipmentMethod(id, "DDP", "Delivered duty paid"));
        await EnsureCodeAsync("PICKUP", id => new ShipmentMethod(id, "PICKUP", "Pickup at our premises"));

        await EnsureCodeAsync("DAMAGED", id => new ReasonCode(id, "DAMAGED", "Damaged goods"));
        await EnsureCodeAsync("WRONGITEM", id => new ReasonCode(id, "WRONGITEM", "Wrong item delivered"));
        await EnsureCodeAsync("LATE", id => new ReasonCode(id, "LATE", "Delivered too late"));
        await EnsureCodeAsync("PRICEDIFF", id => new ReasonCode(id, "PRICEDIFF", "Price difference"));
        await EnsureCodeAsync("CORRECTION", id => new ReasonCode(id, "CORRECTION", "Correction of an entry"));
        await EnsureCodeAsync("RECURRING", id => new ReasonCode(id, "RECURRING", "Recurring entry"));

        await EnsureCodeAsync("DE", id => new CountryRegion(id, "DE", "Germany"));
        await EnsureCodeAsync("FR", id => new CountryRegion(id, "FR", "France"));
        await EnsureCodeAsync("NL", id => new CountryRegion(id, "NL", "Netherlands"));
        await EnsureCodeAsync("BE", id => new CountryRegion(id, "BE", "Belgium"));
        await EnsureCodeAsync("DK", id => new CountryRegion(id, "DK", "Denmark"));
        await EnsureCodeAsync("SE", id => new CountryRegion(id, "SE", "Sweden"));
        await EnsureCodeAsync("NO", id => new CountryRegion(id, "NO", "Norway"));
        await EnsureCodeAsync("ES", id => new CountryRegion(id, "ES", "Spain"));
        await EnsureCodeAsync("IT", id => new CountryRegion(id, "IT", "Italy"));
        await EnsureCodeAsync("CA", id => new CountryRegion(id, "CA", "Canada"));
        await EnsureCodeAsync("AU", id => new CountryRegion(id, "AU", "Australia"));
        await EnsureCodeAsync("ZA", id => new CountryRegion(id, "ZA", "South Africa"));
        await EnsureCodeAsync("RW", id => new CountryRegion(id, "RW", "Rwanda"));

        foreach (var (code, city, country) in new[]
        {
            ("EC1A 1BB", "London", "GB"),
            ("M1 1AE", "Manchester", "GB"),
            ("B1 1BB", "Birmingham", "GB"),
            ("BS1 4DJ", "Bristol", "GB"),
            ("00100", "Nairobi", "KE"),
            ("80100", "Mombasa", "KE"),
            ("80331", "Munich", "DE"),
            ("3011", "Rotterdam", "NL"),
            ("98101", "Seattle", "US"),
            ("02108", "Boston", "US"),
        })
        {
            if (!await Repo<PostCode>().AnyAsync(p => p.Code == code && p.City == city))
            {
                var postCode = new PostCode(NewId(), code, city);
                postCode.Set(city, country, null);
                await Repo<PostCode>().InsertAsync(postCode);
            }
        }

        await EnsureCodeAsync("RETAIL", id => new CustomerPriceGroup(id, "RETAIL", "Retail customers"));
        await EnsureCodeAsync("WHOLESALE", id => new CustomerPriceGroup(id, "WHOLESALE", "Wholesale customers"));
        await EnsureCodeAsync("EXPORT", id => new CustomerPriceGroup(id, "EXPORT", "Export customers"));

        await EnsureCodeAsync("STAFF", id => new Union(id, "STAFF", "Staff association"));
        await EnsureCodeAsync("ADMIN", id => new EmployeeStatisticsGroup(id, "ADMIN", "Administration staff"));
        await EnsureCodeAsync("HOURLY", id => new EmployeeStatisticsGroup(id, "HOURLY", "Paid by the hour"));
        await EnsureCodeAsync("MONTHLY", id => new EmployeeStatisticsGroup(id, "MONTHLY", "Paid monthly"));
        await EnsureCodeAsync("CAR", id => new MiscArticle(id, "CAR", "Company car"));
        await EnsureCodeAsync("LAPTOP", id => new MiscArticle(id, "LAPTOP", "Laptop computer"));
        await EnsureCodeAsync("PHONE", id => new MiscArticle(id, "PHONE", "Mobile phone"));
        await EnsureCodeAsync("KEYS", id => new MiscArticle(id, "KEYS", "Office keys"));
        await EnsureCodeAsync("SALARY", id => new Confidential(id, "SALARY", "Salary details"));
        await EnsureCodeAsync("MEDICAL", id => new Confidential(id, "MEDICAL", "Medical information"));
        await EnsureCodeAsync("DISCIPLINE", id => new Confidential(id, "DISCIPLINE", "Disciplinary matters"));

        await EnsureCodeAsync("BUILDING", id => new FALocation(id, "BUILDING", "Head office building"));
        await EnsureCodeAsync("SALES", id => new FALocation(id, "SALES", "Sales department"));
        await EnsureCodeAsync("PROD", id => new FALocation(id, "PROD", "Production hall"));
        await EnsureCodeAsync("ADMIN", id => new FALocation(id, "ADMIN", "Administration"));
        await EnsureFASubclassAsync("CAR", "Cars", "TANGIBLE");
        await EnsureFASubclassAsync("EQUIPMENT", "Equipment", "TANGIBLE");
        await EnsureFASubclassAsync("FURNITURE", "Furniture and fittings", "TANGIBLE");
        await EnsureFASubclassAsync("BUILDING", "Buildings", "TANGIBLE");
        await EnsureFASubclassAsync("SOFTWARE", "Software licences", "INTANGIBLE");
    }

    /// <summary>The trading partners and goods of the default company, for trying the system out.</summary>
    private async Task SeedDemoMasterDataAsync()
    {
        await EnsureSalespersonAsync("JR", "John Roberts", "Sales representative", 5m);
        await EnsureSalespersonAsync("OF", "Otis Falls", "Sales representative", 5m);
        await EnsureSalespersonAsync("AH", "Annette Hill", "Purchaser", 0m);
        await EnsureSalespersonAsync("LM", "Linda Martin", "Purchasing agent", 0m);

        await EnsureLocationAsync("BLUE", "Blue warehouse", "1 Harbour Road", "London", "EC1A 1BB", "GB");
        await EnsureLocationAsync("RED", "Red warehouse", "12 Mill Lane", "Manchester", "M1 1AE", "GB");
        await EnsureLocationAsync("GREEN", "Green warehouse", "4 Park Street", "Bristol", "BS1 4DJ", "GB");
        await EnsureLocationAsync("YELLOW", "Yellow warehouse", "Enterprise Road", "Nairobi", "00100", "KE");
        await EnsureLocationAsync("WHITE", "White warehouse", "Moi Avenue", "Mombasa", "80100", "KE");

        await EnsureCustomerAsync("C10000", "Trey Research", "Station Road 21", "London", "EC1A 1BB", "GB", "JR", "30D", null, 50000m);
        await EnsureCustomerAsync("C20000", "School of Fine Art", "Oak Street 7", "Manchester", "M1 1AE", "GB", "OF", "14D", null, 20000m);
        await EnsureCustomerAsync("C30000", "Alpine Ski House", "Marienplatz 8", "Munich", "80331", "DE", "PS", "1M(8D)", "EUR", 40000m);
        await EnsureCustomerAsync("C40000", "Relecloud", "Pine Street 1200", "Seattle", "98101", "US", "JR", "30D", "USD", 60000m);
        await EnsureCustomerAsync("C50000", "Coho Winery", "Harbour Side 3", "Bristol", "BS1 4DJ", "GB", "OF", "CM", null, 15000m);
        await EnsureCustomerAsync("C60000", "Fourth Coffee", "Kenyatta Avenue 40", "Nairobi", "00100", "KE", "PS", "30D", null, 25000m);

        await EnsureVendorAsync("V10000", "First Up Consultants", "Bridge Street 5", "London", "EC1A 1BB", "GB", "AH", "30D", null);
        await EnsureVendorAsync("V20000", "Graphic Design Institute", "Colmore Row 18", "Birmingham", "B1 1BB", "GB", "LM", "14D", null);
        await EnsureVendorAsync("V30000", "Wide World Importers", "Coolsingel 40", "Rotterdam", "3011", "NL", "AH", "30D", "EUR");
        await EnsureVendorAsync("V40000", "Nod Publishers", "Beacon Street 9", "Boston", "02108", "US", "LM", "1M(8D)", "USD");
        await EnsureVendorAsync("V50000", "Contoso Furniture Supplies", "Mombasa Road 101", "Nairobi", "00100", "KE", "AH", "30D", null);

        await EnsureItemAsync("1896-S", "ATHENS Desk", "DESK", 1000.8m, 780.7m);
        await EnsureItemAsync("1900-S", "PARIS Guest Chair, black", "CHAIR", 192.8m, 150.4m);
        await EnsureItemAsync("1906-S", "ATHENS Mobile Pedestal", "DESK", 281.4m, 219.5m);
        await EnsureItemAsync("1908-S", "LONDON Swivel Chair, blue", "CHAIR", 190.1m, 148.3m);
        await EnsureItemAsync("1920-S", "ANTWERP Conference Table", "TABLE", 649.4m, 506.6m);
        await EnsureItemAsync("1928-S", "AMSTERDAM Lamp", "LIGHTING", 54.9m, 42.8m);
        await EnsureItemAsync("1936-S", "BERLIN Guest Chair, yellow", "CHAIR", 192.8m, 150.4m);
        await EnsureItemAsync("1960-S", "ROME Guest Chair, green", "CHAIR", 192.8m, 150.4m);
        await EnsureItemAsync("1964-S", "TOKYO Guest Chair, blue", "CHAIR", 192.8m, 150.4m);
        await EnsureItemAsync("1968-S", "MEXICO Swivel Chair, black", "CHAIR", 190.1m, 148.3m);
        await EnsureItemAsync("1972-S", "MUNICH Swivel Chair, yellow", "CHAIR", 190.1m, 148.3m);
        await EnsureItemAsync("1980-S", "MOSCOW Swivel Chair, red", "CHAIR", 190.1m, 148.3m);
        await EnsureItemAsync("1988-S", "SEOUL Guest Chair, red", "CHAIR", 192.8m, 150.4m);
        await EnsureItemAsync("1996-S", "ATLANTA Whiteboard, base", "SUPPLIES", 1397.3m, 1090m);
        await EnsureItemAsync("2000-S", "SYDNEY Swivel Chair, green", "CHAIR", 190.1m, 148.3m);
        await EnsureItemAsync("SVC-INSTALL", "Installation and assembly", "MISC", 75m, 40m, ItemType.Service, "HOUR");
        await EnsureItemAsync("SVC-DELIVERY", "Delivery charge", "MISC", 50m, 30m, ItemType.Service, "PCS");

        await EnsureResourceAsync("LINDA", "Linda Martin", ResourceType.Person, 45m, 90m);
        await EnsureResourceAsync("MARTY", "Marty Horst", ResourceType.Person, 40m, 80m);
        await EnsureResourceAsync("TERRY", "Terry Dodds", ResourceType.Person, 50m, 100m);
        await EnsureResourceAsync("LIFT", "Forklift", ResourceType.Machine, 20m, 35m);
    }

    private async Task EnsureCodeAsync<T>(string code, Func<Guid, T> create)
        where T : CodeTableEntity
    {
        if (!await Repo<T>().AnyAsync(e => e.Code == code))
        {
            await Repo<T>().InsertAsync(create(NewId()));
        }
    }

    private async Task<ItemCategory> EnsureItemCategoryAsync(string code, string description, ItemCategory parent)
    {
        var existing = await Repo<ItemCategory>().FirstOrDefaultAsync(c => c.Code == code);
        if (existing != null)
        {
            return existing;
        }

        return await Repo<ItemCategory>().InsertAsync(
            new ItemCategory(NewId(), code, description, parent?.Id, parent?.Code),
            autoSave: true
        );
    }

    private async Task EnsureFASubclassAsync(string code, string description, string classCode)
    {
        if (!await Repo<FASubclass>().AnyAsync(s => s.Code == code))
        {
            var subclass = new FASubclass(NewId(), code, description);
            subclass.Set(classCode, null);
            await Repo<FASubclass>().InsertAsync(subclass);
        }
    }

    private async Task EnsureSalespersonAsync(string code, string name, string jobTitle, decimal commissionPercent)
    {
        if (!await Repo<SalespersonPurchaser>().AnyAsync(s => s.Code == code))
        {
            var person = new SalespersonPurchaser(NewId(), code, name);
            person.SetContact($"{code.ToLowerInvariant()}@cronus.example", null, jobTitle);
            person.SetCommission(commissionPercent);
            await Repo<SalespersonPurchaser>().InsertAsync(person);
        }
    }

    private async Task EnsureLocationAsync(string code, string description, string address, string city, string postCode, string country)
    {
        if (!await Repo<Location>().AnyAsync(l => l.Code == code))
        {
            var location = new Location(NewId(), code, description);
            location.SetAddress(address, city, postCode, country);
            await Repo<Location>().InsertAsync(location);
        }
    }

    private async Task EnsureCustomerAsync(
        string no,
        string name,
        string address,
        string city,
        string postCode,
        string country,
        string salesperson,
        string paymentTerms,
        string currency,
        decimal creditLimit
    )
    {
        if (await _customerRepository.AnyAsync(c => c.No == no))
        {
            return;
        }

        var customer = new Customer(NewId(), no, name);
        customer.SetAddress(address, city, postCode, country);
        customer.SetContact(null, $"info@{Slug(name)}.example");
        customer.SetPostingGroups("DOMESTIC", "DOMESTIC");
        customer.SetVatBusPostingGroup(country == "GB" ? "DOMESTIC" : "EXPORT");
        customer.SetPaymentTerms(paymentTerms);
        customer.SetSalespersonCode(salesperson);
        customer.SetCreditLimit(creditLimit);
        if (currency != null)
        {
            customer.SetCurrency(currency);
        }

        await _customerRepository.InsertAsync(customer);
    }

    private async Task EnsureVendorAsync(
        string no,
        string name,
        string address,
        string city,
        string postCode,
        string country,
        string purchaser,
        string paymentTerms,
        string currency
    )
    {
        if (await _vendorRepository.AnyAsync(v => v.No == no))
        {
            return;
        }

        var vendor = new Vendor(NewId(), no, name);
        vendor.SetAddress(address, city, postCode, country);
        vendor.SetContact(null, $"sales@{Slug(name)}.example");
        vendor.SetPostingGroups("DOMESTIC", "DOMESTIC");
        vendor.SetVatBusPostingGroup(country == "GB" ? "DOMESTIC" : "EXPORT");
        vendor.SetPaymentTerms(paymentTerms);
        vendor.SetPurchaserCode(purchaser);
        if (currency != null)
        {
            vendor.SetCurrency(currency);
        }

        await _vendorRepository.InsertAsync(vendor);
    }

    private async Task EnsureItemAsync(
        string no,
        string description,
        string categoryCode,
        decimal unitPrice,
        decimal unitCost,
        ItemType type = ItemType.Inventory,
        string unitOfMeasure = "PCS"
    )
    {
        if (await _itemRepository.AnyAsync(i => i.No == no))
        {
            return;
        }

        var category = await Repo<ItemCategory>().FirstOrDefaultAsync(c => c.Code == categoryCode);
        var item = new Item(NewId(), no, description, type, unitOfMeasure, unitPrice, unitCost, category?.Id, category?.Code);
        if (type == ItemType.Service)
        {
            item.SetPostingGroups("SERVICES", null);
        }
        else
        {
            item.SetPostingGroups("RETAIL", "RETAIL");
        }

        item.SetVatProdPostingGroup("STANDARD");
        await _itemRepository.InsertAsync(item);
    }

    private async Task EnsureResourceAsync(string no, string name, ResourceType type, decimal unitCost, decimal unitPrice)
    {
        if (!await Repo<Resource>().AnyAsync(r => r.No == no))
        {
            var resource = new Resource(NewId(), no, name, type);
            resource.Set(type, null, "HOUR", unitCost, unitPrice, 8m, false);
            await Repo<Resource>().InsertAsync(resource);
        }
    }

    private static string Slug(string name)
    {
        var chars = name.ToLowerInvariant().ToCharArray();
        var result = new System.Text.StringBuilder();
        foreach (var c in chars)
        {
            if (char.IsLetterOrDigit(c))
            {
                result.Append(c);
            }
        }

        return result.ToString();
    }
}

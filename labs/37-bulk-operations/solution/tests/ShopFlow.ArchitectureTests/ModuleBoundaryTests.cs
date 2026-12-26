using System.Reflection;
using Microsoft.EntityFrameworkCore;
using ShopFlow.BuildingBlocks.Messaging;
using ShopFlow.Loyalty.Infrastructure;
using ShopFlow.Ordering.Infrastructure.Persistence.EfCore;

namespace ShopFlow.ArchitectureTests;

/// <summary>
/// Lab 27 — the walls of the Modular Monolith. Everything compiles into ONE deployable, so nothing but these tests stops
/// a module from using another module's internals. A module may use: its own projects, the building blocks, and the
/// PUBLIC CONTRACTS of other modules (*.Contracts). Never another module's Domain, Application, Infrastructure — or
/// its tables.
/// </summary>
public class ModuleBoundaryTests
{
    public static TheoryData<string> Modules => ["Ordering", "Inventory", "Catalog", "Loyalty"];   // Lab 36: Loyalty

    private static readonly string[] BuildingBlocks =
        ["ShopFlow.BuildingBlocks.Domain", "ShopFlow.BuildingBlocks.Application", "ShopFlow.BuildingBlocks.Messaging", "ShopFlow.SharedKernel",
         "ShopFlow.BuildingBlocks.Web", "ShopFlow.ServiceDefaults"];   // Lab 35: shared by every HTTP host

    // The Bootstrapper references every module, so loading through it reaches all of them.
    private static readonly Assembly[] AllShopFlowAssemblies = LoadAll();

    private static Assembly[] LoadAll()
    {
        var seen = new Dictionary<string, Assembly>();
        var pending = new Queue<Assembly>([typeof(Program).Assembly]);
        while (pending.TryDequeue(out var assembly))
        {
            if (!seen.TryAdd(assembly.GetName().Name!, assembly)) continue;
            foreach (var reference in ShopFlowReferences(assembly))
                pending.Enqueue(Assembly.Load(reference));
        }
        return [.. seen.Values];
    }

    private static IEnumerable<string> ShopFlowReferences(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!).Where(n => n.StartsWith("ShopFlow.", StringComparison.Ordinal));

    private static bool BelongsTo(string assemblyName, string module) =>
        assemblyName == $"ShopFlow.{module}" || assemblyName.StartsWith($"ShopFlow.{module}.", StringComparison.Ordinal);

    [Theory, MemberData(nameof(Modules))]
    public void A_module_uses_other_modules_only_through_their_contracts(string module)
    {
        var offenders =
            from assembly in AllShopFlowAssemblies
            let name = assembly.GetName().Name!
            where BelongsTo(name, module)
            from reference in ShopFlowReferences(assembly)
            where !BelongsTo(reference, module)
                  && !BuildingBlocks.Contains(reference)
                  && !reference.EndsWith(".Contracts", StringComparison.Ordinal)
            select $"{name} → {reference}";

        offenders.ShouldBeEmpty("A module may only reference another module's *.Contracts project.");
    }

    [Fact]
    public void Only_infrastructure_knows_the_message_broker()
    {
        // Lab 29: Wolverine and RabbitMQ are plumbing. Domain, Application and Contracts stay plain C#: a handler is an
        // IIntegrationEventHandler<T>, an event a record — swapping the broker touches Infrastructure only.
        var offenders =
            from assembly in AllShopFlowAssemblies
            let name = assembly.GetName().Name!
            where name.EndsWith(".Domain", StringComparison.Ordinal) || name.EndsWith(".Application", StringComparison.Ordinal)
                  || name.EndsWith(".Contracts", StringComparison.Ordinal) || name == "ShopFlow.SharedKernel"
            from reference in assembly.GetReferencedAssemblies().Select(a => a.Name!)
            where reference.StartsWith("Wolverine", StringComparison.Ordinal) || reference.StartsWith("RabbitMQ", StringComparison.Ordinal)
                  || reference == "ShopFlow.BuildingBlocks.Messaging"
            select $"{name} → {reference}";

        offenders.ShouldBeEmpty();
    }

    [Fact]
    public void Inventory_no_longer_knows_Ordering()
    {
        // Lab 31: orchestration flips the dependency. Ordering's fulfilment saga ASKS Inventory (Inventory.Contracts);
        // Inventory answers whoever asks and references nothing of Ordering — not even its contract.
        var offenders =
            from assembly in AllShopFlowAssemblies
            let name = assembly.GetName().Name!
            where BelongsTo(name, "Inventory")
            from reference in ShopFlowReferences(assembly)
            where BelongsTo(reference, "Ordering")
            select $"{name} → {reference}";

        offenders.ShouldBeEmpty();
    }

    [Fact]
    public void A_payment_provider_s_model_stays_inside_its_anti_corruption_layer()
    {
        // Lab 30: SaoPay's "00", sp_TxnRef, amounts x100… live in ONE namespace per provider. Domain, Application, the
        // endpoints and the rest of Infrastructure only see PaymentResult / IPaymentGateway — so a new provider, or a
        // provider changing its API, touches one folder. Only the composition root (DependencyInjection, Program, PaymentProviderOptions) wires them.
        string[] providers = ["ShopFlow.Ordering.Infrastructure.Payments.SaoPay", "ShopFlow.Ordering.Infrastructure.Payments.ViXanh"];
        var offenders =
            from assembly in AllShopFlowAssemblies
            from type in assembly.GetTypes()
            let owner = Outermost(type)   // async methods and lambdas compile into nested types: judge their owner
            where !(owner.Namespace is { } ns && providers.Any(p => ns.StartsWith(p, StringComparison.Ordinal)))
                  && owner.Name is not ("DependencyInjection" or "Program" or "PaymentProviderOptions")
            from used in TypesUsedBy(type)
            where used.Namespace is { } usedNs && providers.Any(p => usedNs.StartsWith(p, StringComparison.Ordinal))
            select $"{owner.FullName} → {used.Name}";

        offenders.Distinct().ShouldBeEmpty();
    }

    private static Type Outermost(Type type) => type.DeclaringType is { } outer ? Outermost(outer) : type;

    private static IEnumerable<Type> TypesUsedBy(Type type)
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        IEnumerable<Type> used =
        [
            .. type.GetFields(all).Select(f => f.FieldType),
            .. type.GetProperties(all).Select(p => p.PropertyType),
            .. type.GetMethods(all).SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)),
            .. type.GetConstructors(all).SelectMany(c => c.GetParameters().Select(p => p.ParameterType)),
            .. type.GetInterfaces(),
            .. type.BaseType is { } b ? [b] : Array.Empty<Type>(),
            .. type.GetMethods(all).SelectMany(BodyReferences),
        ];
        return used.SelectMany(t => t.IsGenericType ? t.GetGenericArguments().Append(t) : [t]);
    }

    /// <summary>Types a method body mentions (new, calls, casts) — read from its IL tokens.</summary>
    private static IEnumerable<Type> BodyReferences(MethodInfo method)
    {
        var il = method.GetMethodBody()?.GetILAsByteArray();
        if (il is null) yield break;
        for (var i = 0; i + 4 < il.Length; i++)
        {
            var token = BitConverter.ToInt32(il, i + 1);
            var table = token >>> 24;
            if (table is not (0x01 or 0x02 or 0x06 or 0x0A or 0x1B or 0x2B)) continue;
            Type? found = null;
            try
            {
                found = table switch
                {
                    0x01 or 0x02 or 0x1B => method.Module.ResolveType(token, method.DeclaringType?.GetGenericArguments(), method.GetGenericArguments()),
                    _ => method.Module.ResolveMember(token, method.DeclaringType?.GetGenericArguments(), method.GetGenericArguments())?.DeclaringType,
                };
            }
            catch (ArgumentException) { }
            catch (BadImageFormatException) { }
            if (found is not null) yield return found;
        }
    }

    [Fact]
    public void Contracts_reference_no_ShopFlow_project()
    {
        // A contract is what other modules compile against: plain records and interfaces, no domain, no building blocks.
        var offenders =
            from assembly in AllShopFlowAssemblies
            let name = assembly.GetName().Name!
            where name.EndsWith(".Contracts", StringComparison.Ordinal)
            from reference in ShopFlowReferences(assembly)
            select $"{name} → {reference}";

        offenders.ShouldBeEmpty();
    }

    [Fact]
    public void Building_blocks_know_no_module()
    {
        var offenders =
            from assembly in AllShopFlowAssemblies
            let name = assembly.GetName().Name!
            where BuildingBlocks.Contains(name)
            from reference in ShopFlowReferences(assembly)
            where !BuildingBlocks.Contains(reference)
            select $"{name} → {reference}";

        offenders.ShouldBeEmpty();
    }

    /// <summary>
    /// Lab 34: the strangler facade talks to the legacy app over HTTP ONLY — its URLs are the seam. Referencing the
    /// legacy project (to reuse its entities or its DbContext, "just for now") would weld the new code to the old one
    /// and the legacy app could never be switched off.
    /// </summary>
    [Fact]
    public void The_new_code_never_references_the_legacy_app() =>
        AllShopFlowAssemblies.Select(a => a.GetName().Name).ShouldNotContain("ShopFlow.Legacy");

    [Fact]
    public void Every_module_assembly_was_found() =>
        AllShopFlowAssemblies.Select(a => a.GetName().Name).ShouldContain("ShopFlow.Inventory.Domain");

    /// <summary>
    /// The DATA wall: a module's DbContext maps only its own module's types, and only tables in its own schema.
    /// Mapping inventory tables from Ordering (a "quick JOIN") compiles, runs — and couples Ordering to data
    /// Inventory is free to change. This test is what stops it.
    /// Lab 28: the building blocks' InboxMessage is allowed — each module keeps ITS OWN copy of the table, in its own
    /// schema, never a shared one. Lab 29: Wolverine's envelopes live in schema "wolverine".
    /// Lab 32: Inventory has no DbContext any more — its data are events in Marten (see the next test).
    /// </summary>
    [Fact]
    public void The_Ordering_DbContext_maps_only_its_own_tables_in_its_own_schema()
    {
        using DbContext db = new OrderingDbContext(new DbContextOptionsBuilder<OrderingDbContext>().UseNpgsql("Host=unused").Options);

        // Lab 37: the one exception — Wolverine's envelopes, mapped so that they are saved in the same batch as the orders.
        // They belong to no module: it is the messaging library's own schema, and nobody queries it.
        var offenders = db.Model.GetEntityTypes()
            .Where(e => e.GetSchema() != MessagingSettings.WolverineSchema)
            .Where(e => !(BelongsTo(e.ClrType.Assembly.GetName().Name!, "Ordering") || BuildingBlocks.Contains(e.ClrType.Assembly.GetName().Name!))
                        || (e.GetSchema() ?? "public") != "ordering")
            .Select(e => $"{e.DisplayName()} ({e.ClrType.Assembly.GetName().Name}) → {e.GetSchema()}.{e.GetTableName()}");

        offenders.ShouldBeEmpty("The Ordering DbContext must map only Ordering types, in the \"ordering\" schema.");
    }

    /// <summary>
    /// Lab 36: the same data wall for the Loyalty context — its accounts in schema "loyalty", nothing of Ordering.
    /// "Just read loyalty.Accounts from the checkout" is the shared-database anti-pattern this test refuses.
    /// </summary>
    [Fact]
    public void The_Loyalty_DbContext_maps_only_its_own_tables_in_its_own_schema()
    {
        using DbContext db = new LoyaltyDbContext(new DbContextOptionsBuilder<LoyaltyDbContext>().UseNpgsql("Host=unused").Options);

        var offenders = db.Model.GetEntityTypes()
            .Where(e => !BelongsTo(e.ClrType.Assembly.GetName().Name!, "Loyalty") || (e.GetSchema() ?? "public") != "loyalty")
            .Select(e => $"{e.DisplayName()} → {e.GetSchema()}.{e.GetTableName()}");

        offenders.ShouldBeEmpty();
    }

    /// <summary>
    /// Lab 36: Loyalty is DOWNSTREAM of Ordering (it reads Ordering's published events) and Ordering conforms to
    /// Loyalty's tier changes — each through the other's CONTRACT only. Neither knows the other's model.
    /// </summary>
    [Fact]
    public void Ordering_and_Loyalty_know_each_other_only_through_their_contracts()
    {
        var offenders =
            from assembly in AllShopFlowAssemblies
            let name = assembly.GetName().Name!
            where BelongsTo(name, "Ordering") || BelongsTo(name, "Loyalty")
            let other = BelongsTo(name, "Ordering") ? "Loyalty" : "Ordering"
            from reference in ShopFlowReferences(assembly)
            where BelongsTo(reference, other) && reference != $"ShopFlow.{other}.Contracts"
            select $"{name} → {reference}";

        offenders.ShouldBeEmpty();
    }

    /// <summary>
    /// Lab 36 — a FITNESS FUNCTION for a decision: the loyalty points left the Customer aggregate (a god aggregate every
    /// team wrote to). Putting them back "because Customer is right there" would be the first step back.
    /// </summary>
    [Fact]
    public void Loyalty_points_live_only_in_the_Loyalty_context()
    {
        var offenders =
            from assembly in AllShopFlowAssemblies
            let name = assembly.GetName().Name!
            where !BelongsTo(name, "Loyalty")
                  && (name.EndsWith(".Domain", StringComparison.Ordinal) || name.EndsWith(".Application", StringComparison.Ordinal)
                      || name.EndsWith(".Contracts", StringComparison.Ordinal))   // the MODELS (seed data and migrations may still name the old column)
            from type in assembly.GetTypes()
            from property in type.GetProperties()
            where property.Name.Contains("LoyaltyPoints", StringComparison.Ordinal) || property.Name == "PointsMultiplier"
            select $"{type.FullName}.{property.Name}";

        offenders.ShouldBeEmpty();
    }

    /// <summary>
    /// Lab 32: the event store is a DETAIL of Inventory's infrastructure. Its domain (the events, the fold) and its
    /// application layer know nothing of Marten, and no other module can reach Inventory's streams through it.
    /// </summary>
    [Fact]
    public void Only_the_Inventory_infrastructure_knows_the_event_store()
    {
        var offenders =
            from assembly in AllShopFlowAssemblies
            let name = assembly.GetName().Name!
            where name != "ShopFlow.Inventory.Infrastructure" && name != "ShopFlow.Bootstrapper"
            from reference in assembly.GetReferencedAssemblies()
            where reference.Name is "Marten" || reference.Name!.StartsWith("JasperFx.Events", StringComparison.Ordinal)
            select $"{name} → {reference.Name}";

        offenders.ShouldBeEmpty();
    }
}

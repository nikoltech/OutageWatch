using System.Reflection;
using NetArchTest.Rules;
using OutageWatch.Core.Domain;
using OutageWatch.Notifier.Infrastructure;
using OutageWatch.Tests.Architecture.Fixtures.Clean;
using OutageWatch.Tests.Architecture.Fixtures.Source;

// Block namespaces: the fixtures need several namespaces, which C# cannot mix with a file-scoped one.
namespace OutageWatch.Tests.Architecture
{
    /// <summary>
    /// LayerBoundaryTests guard the layer boundaries from architecture.md: without them Domain reaching into
    /// Application, or one Infrastructure adapter into another, compiles and goes unnoticed.
    /// </summary>
    public class LayerBoundaryTests
    {
        private const string DomainNamespace = "OutageWatch.Core.Domain";
        private const string ApplicationNamespace = "OutageWatch.Core.Application";
        private const string AdapterRoot = "OutageWatch.Notifier.Infrastructure.";
        private const string SharedHelper = "Resilience";
        private const string FixturesRoot = "OutageWatch.Tests.Architecture.Fixtures.";

        [Fact]
        public void Domain_DoesNotDependOnApplication()
        {
            var violations = FindViolations(typeof(DaySchedule).Assembly, DomainNamespace, [ApplicationNamespace]);

            Assert.Empty(violations);
        }

        [Fact]
        public void Adapters_DoNotDependOnEachOther()
        {
            var adapters = FindAdapters();

            // guards against the rule passing on an empty list if the folders are renamed
            Assert.Contains("Dtek", adapters);
            Assert.Contains("Messengers", adapters);
            Assert.Contains("State", adapters);

            var violations = adapters.SelectMany(adapter => FindViolations(
                typeof(DependencyInjection).Assembly,
                AdapterRoot + adapter,
                adapters.Where(other => other != adapter).Select(other => AdapterRoot + other)));

            Assert.Empty(violations);
        }

        [Fact]
        public void FindViolations_ForbiddenDependency_ReportsTypeAndNamespace()
        {
            var violation = Assert.Single(FindViolations(
                typeof(Violator).Assembly,
                FixturesRoot + "Source",
                [FixturesRoot + "Target"]));

            Assert.Contains(nameof(Violator), violation);
            Assert.Contains(FixturesRoot + "Target", violation);
        }

        [Fact]
        public void FindViolations_AllowedDependency_ReportsNothing() =>
            Assert.Empty(FindViolations(
                typeof(Independent).Assembly,
                FixturesRoot + "Clean",
                [FixturesRoot + "Target"]));

        [Fact]
        public void FindViolations_EmptyNamespace_Throws() =>
            Assert.Throws<InvalidOperationException>(() => FindViolations(
                typeof(Violator).Assembly,
                FixturesRoot + "Missing",
                [FixturesRoot + "Target"]));

        private static List<string> FindAdapters() =>
            typeof(DependencyInjection).Assembly.GetTypes()
                .Select(type => type.Namespace)
                .OfType<string>()
                .Where(ns => ns.StartsWith(AdapterRoot, StringComparison.Ordinal))
                .Select(ns => ns[AdapterRoot.Length..].Split('.')[0])
                .Where(adapter => adapter != SharedHelper)
                .Distinct()
                .Order()
                .ToList();

        /// <exception cref="InvalidOperationException">The namespace has no types, so the rule would pass vacuously.</exception>
        private static List<string> FindViolations(Assembly assembly, string ns, IEnumerable<string> forbiddenNamespaces)
        {
            var types = Types.InAssembly(assembly).That().ResideInNamespace(ns);
            if (!types.GetTypes().Any())
                throw new InvalidOperationException($"Namespace '{ns}' has no types in {assembly.GetName().Name}.");

            return forbiddenNamespaces
                .SelectMany(forbidden => types.ShouldNot().HaveDependencyOn(forbidden).GetResult().FailingTypeNames
                    ?.Select(typeName => $"{typeName} -> {forbidden}") ?? [])
                .ToList();
        }
    }
}

namespace OutageWatch.Tests.Architecture.Fixtures.Target
{
    internal class Dependency;
}

namespace OutageWatch.Tests.Architecture.Fixtures.Source
{
    internal class Violator
    {
        public Target.Dependency? Field { get; set; }
    }
}

namespace OutageWatch.Tests.Architecture.Fixtures.Clean
{
    internal class Independent
    {
        public string? Name { get; set; }
    }
}

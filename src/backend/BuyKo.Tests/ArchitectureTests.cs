using System.Reflection;
using BuyKo.Api.Controllers;
using BuyKo.Data.Entities;
using Microsoft.AspNetCore.Mvc;

namespace BuyKo.Tests;

/// <summary>
/// Guards the layering rule (docs/architecture.md):
/// Controllers -> Services -> DB services. Controllers never touch BuyKo.Data.
/// </summary>
public sealed class ArchitectureTests
{
    private static readonly Assembly DataAssembly = typeof(ProductEntity).Assembly;
    private static readonly Assembly ServicesAssembly = typeof(BuyKo.Services.ServiceCollectionExtensions).Assembly;

    public static TheoryData<string> ControllerNames()
    {
        var data = new TheoryData<string>();
        foreach (var controller in Controllers())
        {
            data.Add(controller.Name);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ControllerNames))]
    public void Controller_InjectsNothingFromDataLayer(string controllerName)
    {
        var controller = Controllers().Single(c => c.Name == controllerName);

        var dataDependencies = controller.GetConstructors()
            .SelectMany(c => c.GetParameters())
            .Select(p => p.ParameterType)
            .Where(t => t.Assembly == DataAssembly)
            .Select(t => t.Name);

        Assert.Empty(dataDependencies);
    }

    [Theory]
    [MemberData(nameof(ControllerNames))]
    public void Controller_DoesNotReturnEntities(string controllerName)
    {
        var controller = Controllers().Single(c => c.Name == controllerName);

        var leakedTypes = controller
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .SelectMany(m => WithGenericArguments(m.ReturnType))
            .Where(t => t.Assembly == DataAssembly)
            .Select(t => t.Name);

        Assert.Empty(leakedTypes);
    }

    [Fact]
    public void Services_DoNotDependOnAspNetCore()
    {
        var references = ServicesAssembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty);

        Assert.DoesNotContain(references, name => name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    private static IEnumerable<Type> Controllers() =>
        typeof(ProductsController).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract);

    private static IEnumerable<Type> WithGenericArguments(Type type) =>
        [type, .. type.GetGenericArguments().SelectMany(WithGenericArguments)];
}

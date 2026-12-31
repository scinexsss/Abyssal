using System;
using System.Reflection;
using Xunit;

namespace Abyssal.Simulation.Tests;

public class ArchitectureTests
{
    [Fact]
    public void SimulationDoesNotReferenceGodot()
    {
        var simulation = Assembly.Load("Abyssal.Simulation");

        Assert.DoesNotContain(
            simulation.GetReferencedAssemblies(),
            reference => reference.Name!.StartsWith("Godot", StringComparison.OrdinalIgnoreCase));
    }
}

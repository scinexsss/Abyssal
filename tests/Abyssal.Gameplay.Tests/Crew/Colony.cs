using System;
using System.Linq;
using Abyssal.Gameplay.Crew;

namespace Abyssal.Gameplay.Tests.Crew;

/// <summary>A crew using the game's own balancing data, in a test world.</summary>
internal sealed class Colony
{
    public const double Step = 0.1;

    public Colony(Func<CrewDefinitions, CrewDefinitions>? change = null)
    {
        Definitions = CrewDefinitions.LoadDefault();
        Definitions = change?.Invoke(Definitions) ?? Definitions;
        Crew = new CrewSystem(Definitions, World);
    }

    public CrewDefinitions Definitions { get; }

    public TestWorld World { get; } = new();

    public CrewSystem Crew { get; }

    public void Run(double seconds)
    {
        for (var i = 0; i < Math.Round(seconds / Step); i++)
        {
            Crew.Advance(Step);
        }
    }

    /// <summary>Runs until something is true, and fails if it takes longer than the limit.</summary>
    public void RunUntil(Func<bool> done, double limitSeconds)
    {
        for (var elapsed = 0.0; !done(); elapsed += Step)
        {
            if (elapsed > limitSeconds)
            {
                throw new TimeoutException($"Did not happen within {limitSeconds} seconds.");
            }

            Crew.Advance(Step);
        }
    }

    /// <summary>Has a member earn and spend points on a skill, working where they stand.</summary>
    public void Teach(CrewMember member, params string[] skills)
    {
        foreach (var skill in skills)
        {
            while (!member.CanUnlock(skill))
            {
                var practice = Crew.AddTask("haul", member.Position, 10);
                Crew.Order(member, practice);
                RunUntil(() => !Crew.Tasks.Contains(practice), 1000);
            }

            member.Unlock(skill);
        }
    }
}

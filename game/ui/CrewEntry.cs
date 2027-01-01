using System.Linq;
using Abyssal.Gameplay.Crew;
using Godot;

namespace Abyssal.Ui;

/// <summary>One crew member in the <see cref="CrewPanel"/>: what they are doing, and what they will need first.</summary>
public partial class CrewEntry : VBoxContainer
{
    private CrewMember _member = null!;
    private CrewDefinitions _definitions = null!;
    private Label _activity = null!;
    private StatRow _need = null!;
    private StatRow _health = null!;

    public void Setup(CrewMember member, CrewDefinitions definitions)
    {
        _member = member;
        _definitions = definitions;
        _activity = GetNode<Label>("Activity");
        _need = GetNode<StatRow>("Need");
        _health = GetNode<StatRow>("Health");
        GetNode<Label>("Name").Text = member.Name;
    }

    public override void _Process(double delta)
    {
        _activity.Text = DescribeActivity();
        _health.ShowShare(_member.Health / CrewMember.FullLevel);
        var lowest = _definitions.Needs.MinBy(ShareOf)!;
        _need.ShowCaption(lowest.Name);
        _need.ShowShare(ShareOf(lowest));
    }

    private double ShareOf(NeedDefinition need) => _member.NeedLevel(need.Id) / _member.NeedCapacity(need.Id);

    private string DescribeActivity() => _member switch
    {
        { IsAlive: false } => "Dead",
        { NeedInUse: { } need } => need.Activity,
        { RecoveringNeed: { } need } => $"Going to get {need.Name.ToLowerInvariant()}",
        { CurrentTask: { } task } => task.Description,
        { IsOnStressBreak: true } => "Too stressed to work",
        _ => "Nothing to do",
    };
}

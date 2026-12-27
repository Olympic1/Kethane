namespace Kethane.Modules.Drill;

/// <summary>
/// A module that moves a drill in and out.
/// </summary>
public interface IExtractorAnimator
{
    ExtractorState CurrentState { get; }
    void Deploy();
    void Retract();
}

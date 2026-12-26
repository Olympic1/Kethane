namespace Kethane.Modules.Drill
{
    public interface IExtractorAnimator
    {
        ExtractorState CurrentState { get; }
        void Deploy();
        void Retract();
    }
}

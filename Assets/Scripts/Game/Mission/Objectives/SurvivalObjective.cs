/// <summary>
/// Hayatta kalma görevi (görev listesinde dalga ve ihlal durumunu gösterir). Görevi kendisi bitirmez:
/// SurvivalDirector mevzi düşünce, MissionManager oyuncu ölünce bitirir.
/// </summary>
public class SurvivalObjective : Objective
{
    public override bool IsConstraint => true;
    public override string DefaultDescription => "Mevziyi savun";

    public override string Progress
    {
        get
        {
            SurvivalDirector d = SurvivalDirector.Instance;
            if (!d) return "";
            return d.Wave == 0 ? "hazırlan" : $"dalga {d.Wave}  ·  ihlal {d.Breaches}/{SurvivalDirector.MaxBreaches}";
        }
    }
}

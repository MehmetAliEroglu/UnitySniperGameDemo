using UnityEngine;

/// <summary>
/// Kısıt: komutan konvoyla bölgeden çıkmamalı. Komutanlı araç yolun sonuna ulaşırsa görev kaybedilir.
/// İlerleme metni: yola çıkışa kalan süre ya da hedefin kalan yolu.
/// </summary>
public class ConvoyEscapeObjective : Objective
{
    public Convoy convoy;

    public override bool IsConstraint => true;
    public override string DefaultDescription => "Konvoy bölgeden çıkmadan hedefi vur";

    public override string Progress
    {
        get
        {
            if (!convoy || State != Status.Active) return "";
            switch (convoy.State)
            {
                case Convoy.Phase.Waiting: return $"yola çıkış {FormatTime(convoy.StartsIn)}";
                case Convoy.Phase.Stopped: return "kontrol noktasında";
            }
            if (convoy.VipOnFoot) return "araç durdu";
            return $"{Mathf.CeilToInt(convoy.VipRemainingDistance)} m";
        }
    }

    public override void Tick(float deltaTime)
    {
        if (State == Status.Active && convoy && convoy.Escaped) Fail();
    }
}

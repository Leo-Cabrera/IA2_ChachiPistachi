using UnityEngine;

public class EvolucionGOAP : GAction
{
    private bool evolucionRealizada;

    public override bool IsAchievable()
    {
        ControlUnidades control = ControlUnidades.instance;
        return control != null && control.PuedeEvolucionar(unidad);
    }

    public override bool PrePerform()
    {
        return IsAchievable();
    }

    public override void IniciateAction()
    {
        ControlUnidades control = ControlUnidades.instance;
        evolucionRealizada = control != null && control.IntentarEvolucionar(unidad);
        finished = true;
    }

    public override bool PostPerform()
    {
        return evolucionRealizada;
    }
}

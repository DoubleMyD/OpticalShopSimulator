// Probe day-cycle phase + composition root state in play mode.
var root = OpticalShop.Adapters.Composition.GameCompositionRoot.Instance;
if (root == null)
{
    UnityEngine.Debug.Log("[probe-eval] root=NULL");
    return "NULL";
}
var dc = root.DayCycleRepository.GetDayCycle();
UnityEngine.Debug.Log($"[probe-eval] phase={dc.CurrentPhase} day={dc.CurrentDay} timer={dc.OperationalTimerRemaining}");
return dc.CurrentPhase.ToString();
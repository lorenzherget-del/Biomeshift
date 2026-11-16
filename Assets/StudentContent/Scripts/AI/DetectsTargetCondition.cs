using AI;
using System;
using Unity.Behavior;
using UnityEngine;

[Serializable, Unity.Properties.GeneratePropertyBag]
[Condition(name: "DetectsTargetCondition", story: "[Sensor] detects Target is [Expected]", category: "Conditions", id: "8a604d982ffab966bc3f4803849f0f57")]
public partial class DetectsTargetCondition : Condition
{
    [SerializeReference] public BlackboardVariable<RangeSensor> Sensor;
    [SerializeReference] public BlackboardVariable<bool> Expected = new BlackboardVariable<bool>(true);

    public override bool IsTrue()
    {
        if (Sensor == null || Sensor.Value == null) return false;
        return Sensor.Value.IsTargetInRange() == Expected.Value;
    }
}

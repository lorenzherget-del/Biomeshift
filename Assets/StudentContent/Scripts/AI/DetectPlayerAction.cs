using System;
using AI;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using UnityEngine.AI;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "DetectPlayer", story: "[Agent] detects [Target]", category: "Action", id: "49137e9b334e5df989e5b948c5525867")]
public partial class DetectPlayerAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<GameObject> Target;

    private NavMeshAgent m_Agent;
    private RangeSensor m_Sensor;
    
    protected override Status OnStart()
    {
        m_Agent = Agent.Value.GetComponent<NavMeshAgent>();
        m_Sensor = Agent.Value.GetComponent<RangeSensor>();
        
        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        var canSeeTarget = m_Sensor.IsTargetInRange();
        return canSeeTarget ? Status.Success : Status.Running;
    }

    protected override void OnEnd()
    {
    }
}


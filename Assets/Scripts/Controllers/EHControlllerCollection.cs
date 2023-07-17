using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.Training;
using UnityEngine;

[CreateAssetMenu(fileName = "ControllerCollection", menuName = "ScriptableObjects/ControllerCollection", order = 1)]
public class EHControlllerCollection : ScriptableObject
{
    public EHPlayerController PlayerController;
    public EHPlayerControllerTraining PlayerControllerTraining;
    public EHTrainingController TrainingController;
    public EHUIController UIController;
    public EHBaseController DefaultController;
    public EHAIController AIController;
}

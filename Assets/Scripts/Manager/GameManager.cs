using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    #region Singleton_Var
    public static GameManager Instance { get; private set; }
#endregion
    public Transform[] Vehicles;
    
    private void Awake()
    {
        #region Singleton_Awake
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        #endregion
        LoadVehicles();
    }
    private void LoadVehicles()
    {
        // CarController her vehicle için ortaktır.
        CarController[] controllers = FindObjectsByType<CarController>(FindObjectsSortMode.None);
        Vehicles = new Transform[controllers.Length];
        for (int i = 0; i < controllers.Length; i++)
        {
            Vehicles[i] = controllers[i].transform;
        }
    }
}

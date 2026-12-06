using System;
using UnityEngine;
using UnityEngine.Rendering;

public class TimeTravel_ManagerInfo : MonoBehaviour
{
    [Header("Player")]
    public GameObject playerModel;

    [Header("World")]
    public GameObject mapCollection;

    [Header("Assets")]
    public Material skybox;
    public VolumeProfile volumeProfile;
}

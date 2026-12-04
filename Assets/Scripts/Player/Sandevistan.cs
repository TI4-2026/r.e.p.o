using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Sandevistan : MonoBehaviour
{
    [SerializeField] private PlayerDash playerDash;
    public float activetime = 2f;

    [Header("Mesh Related")]
    public float meshRefreshRate = 0.1f;
    public float meshDestroyDelay = 3f;
    public Transform positionToSpawn;

    [Header("Shader Related")]
    public Material mat;
    public string shaderVarRef;
    public float shaderVarRate = 0.1f;
    public float shaderVarRefreshRate = 0.05f;

    private bool isTrailActive;
    private SkinnedMeshRenderer[] skinnedMeshRenderer;
    private readonly List<GameObject> trailObjects = new List<GameObject>();
    private readonly List<Mesh> trailMeshes = new List<Mesh>();
    private readonly List<Material> trailMaterials = new List<Material>();

    void OnEnable()
    {
        playerDash.SetSandevistan(this);
    }

    private void OnDisable()
    {
        // TimeTravel disables one character model while enabling the other. Unity
        // stops this object's coroutines on deactivation, so reset their state here.
        StopAllCoroutines();
        isTrailActive = false;
        skinnedMeshRenderer = null;
        ClearTrailObjects();
    }
    
    // ------------------- Public Methods -------------------
    
    public void ActivateTrailExternally(float durationOverride = -1f)
    {
        if (!isTrailActive)
        {
            isTrailActive = true;
            float duration = durationOverride >= 0f ? durationOverride : activetime;
            StartCoroutine(ActivateTrail(duration));
        }
    }

    public void ClearTrailExternally()
    {
        StopAllCoroutines();
        isTrailActive = false;
        skinnedMeshRenderer = null;
        ClearTrailObjects();
    }
    
    // ------------------- Private Methods -------------------
    
    IEnumerator ActivateTrail (float timeActive)
    {
        while (timeActive > 0)
        {
            timeActive -= meshRefreshRate;
            trailObjects.RemoveAll(trailObject => trailObject == null);
            trailMeshes.RemoveAll(trailMesh => trailMesh == null);
            trailMaterials.RemoveAll(trailMaterial => trailMaterial == null);

            if (skinnedMeshRenderer == null)
            {
                skinnedMeshRenderer = GetComponentsInChildren<SkinnedMeshRenderer>();
            }

            if (positionToSpawn == null)
            {
                break;
            }

            for (int i = 0; i < skinnedMeshRenderer.Length; i++)
            {
                if (skinnedMeshRenderer[i] == null || !skinnedMeshRenderer[i].enabled)
                {
                    continue;
                }

                GameObject gObj = new GameObject();
                trailObjects.Add(gObj);
                gObj.transform.SetPositionAndRotation(positionToSpawn.position, positionToSpawn.rotation);

                /*MeshRenderer mr = gObj.AddComponent<MeshRenderer>();
                MeshFilter mf = gObj.AddComponent<MeshFilter>();

                Mesh mesh = new Mesh();
                skinnedMeshRenderer[i].BakeMesh(mesh);
                trailMeshes.Add(mesh);

                mf.mesh = mesh;
                Material[] materiais = new Material[mesh.subMeshCount];

                for (int j = 0; j < materiais.Length; j++)
                {
                    materiais[j] = mat;
                }

                mr.materials = materiais;
                Material trailMaterial = mr.material;
                trailMaterials.Add(trailMaterial);

                StartCoroutine (AnimateMaterialFloat(trailMaterial, 0, shaderVarRate, shaderVarRefreshRate));*/

                MeshRenderer mr = gObj.AddComponent<MeshRenderer>();
                MeshFilter mf = gObj.AddComponent<MeshFilter>();

                Mesh mesh = new Mesh();
                skinnedMeshRenderer[i].BakeMesh(mesh);
                trailMeshes.Add(mesh);

                mf.mesh = mesh;

                Material[] materiais = new Material[mesh.subMeshCount];

                for (int j = 0; j < materiais.Length; j++)
                {
                    materiais[j] = new Material(mat);
                    trailMaterials.Add(materiais[j]);
                }

                mr.materials = materiais;

                StartCoroutine(AnimateMaterialsFloat(materiais, 0, shaderVarRate, shaderVarRefreshRate));

                /*Destroy (gObj, meshDestroyDelay);
                Destroy (mesh, meshDestroyDelay);
                Destroy (trailMaterial, meshDestroyDelay);*/

                Destroy(gObj, meshDestroyDelay);
                Destroy(mesh, meshDestroyDelay);

                for (int j = 0; j < materiais.Length; j++)
                {
                    Destroy(materiais[j], meshDestroyDelay);
                }
            }

            yield return new WaitForSeconds(meshRefreshRate);
        }
        
        isTrailActive = false;
    }

    private void ClearTrailObjects()
    {
        foreach (GameObject trailObject in trailObjects)
        {
            if (trailObject != null)
            {
                Destroy(trailObject);
            }
        }

        foreach (Mesh trailMesh in trailMeshes)
        {
            if (trailMesh != null)
            {
                Destroy(trailMesh);
            }
        }

        foreach (Material trailMaterial in trailMaterials)
        {
            if (trailMaterial != null)
            {
                Destroy(trailMaterial);
            }
        }

        trailObjects.Clear();
        trailMeshes.Clear();
        trailMaterials.Clear();
    }

    /*IEnumerator AnimateMaterialFloat(Material mat, float goal, float rate, float meshRefreshRate)
    {
        float valueToAnimate = mat.GetFloat(shaderVarRef);

        while (valueToAnimate > goal)
        {
            valueToAnimate -= rate;
            mat.SetFloat(shaderVarRef, valueToAnimate);
            yield return new WaitForSeconds(meshRefreshRate);
        }
    }*/

    IEnumerator AnimateMaterialsFloat(Material[] materiais, float goal, float rate, float refreshRate)
    {
        float valueToAnimate = materiais[0].GetFloat(shaderVarRef);

        while (valueToAnimate > goal)
        {
            valueToAnimate -= rate;

            for (int i = 0; i < materiais.Length; i++)
            {
                materiais[i].SetFloat(shaderVarRef, valueToAnimate);
            }

            yield return new WaitForSeconds(refreshRate);
        }
    }
}

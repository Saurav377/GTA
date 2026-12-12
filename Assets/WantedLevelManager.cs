using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using UnityEngine.UI;
using TMPro;

public class WantedLevelManager : MonoBehaviour
{
    [Header("Wanted Settings")]
    [Range(0, 200)] public int wantedLevel = 0;   // Wanted level from 0–200
    public GameObject copPrefab;                  // Cop prefab to spawn
    public Transform player;                      // Reference to the player
    public float spawnDistance = 100f;            // Distance from player to spawn cops
    public float spawnInterval = 15f;             // Time between spawns
    public RawImage[] stars;
    public GameObject WantedDisplay;

    private Coroutine spawnRoutine;

    [Header("Cop Tracking")]
    public int currentCopCount = 0;               // How many cops exist right now

    void Start()
    {
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    public void IncreaseWantedLevel(int amount)
    {
        wantedLevel = Mathf.Clamp(wantedLevel + amount, 0, 200);
        UpdateSpawnRoutine();
        UpdateStars();
    }

    public void DecreaseCopCount()
    {
        currentCopCount = Mathf.Max(0, currentCopCount - 1);
    }

    private void UpdateSpawnRoutine()
    {
        // Stop old routine
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }

        // Start new routine if wanted level is 20+
        if (wantedLevel >= 20)
            spawnRoutine = StartCoroutine(SpawnCopsRoutine());
    }

    void UpdateStars()
    {
        int starsCount = 0;
        if (wantedLevel >= 200)
        {
            starsCount = 5;
        }
        else if (wantedLevel >= 150) 
        {
            starsCount = 4;
        }
        else if (wantedLevel >= 100)
        {
            starsCount = 3;
        }
        else if (wantedLevel >= 50)
        {
            starsCount = 2;
        }
        else if (wantedLevel >= 20)
        {
            WantedDisplay.SetActive(true);
            starsCount = 1;
        }

        for (int i = 0; i < starsCount; i++)
        {
            Color c = stars[i].color;   // get current color
            c.a = 1f;                   // set alpha to fully opaque (0 to 1, not 0 to 255)
            stars[i].color = c;         // assign it back
        }
    }

    private IEnumerator SpawnCopsRoutine()
    {
        Debug.Log("Spawning cops wave...");

        while (true)
        {
            int copsToSpawn = GetCopsPerWave();
            int maxCops = GetMaxCopsAllowed();

            for (int i = 0; i < copsToSpawn; i++)
            {
                if (currentCopCount < maxCops)
                {
                    SpawnCop();
                }
                else
                {
                    Debug.Log("Reached max cop limit: " + maxCops);
                    break; // Stop spawning this wave
                }
            }

            yield return new WaitForSeconds(spawnInterval);
        }
    }

    private int GetCopsPerWave()
    {
        if (wantedLevel >= 200) return 10;
        if (wantedLevel >= 150) return 8;
        if (wantedLevel >= 100) return 6;
        if (wantedLevel >= 50) return 4;
        if (wantedLevel >= 20) return 2;
        return 0;
    }

    private int GetMaxCopsAllowed()
    {
        if (wantedLevel >= 200) return 20;
        if (wantedLevel >= 150) return 15;
        if (wantedLevel >= 100) return 10;
        if (wantedLevel >= 50) return 5;
        if (wantedLevel >= 20) return 3;
        return 0;
    }

    private void SpawnCop()
    {
        Vector3 randomDirection = Random.insideUnitSphere * spawnDistance;
        randomDirection += player.position;

        NavMeshHit hit;

        if (NavMesh.SamplePosition(randomDirection, out hit, spawnDistance, NavMesh.AllAreas))
        {
            GameObject cop = Instantiate(copPrefab, hit.position, Quaternion.identity);
            currentCopCount++;
            Debug.Log("Spawned cop at " + hit.position + " | Current cops: " + currentCopCount);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance { get; private set; }

    private readonly Dictionary<GameObject, Queue<GameObject>> pools = new();
    private readonly Dictionary<GameObject, GameObject> instanceToPrefab = new();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (!pools.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>();
            pools[prefab] = queue;
        }

        GameObject instance;
        if (queue.Count > 0)
        {
            instance = queue.Dequeue();
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.SetActive(true);
        }
        else
        {
            instance = Instantiate(prefab, position, rotation);
            instanceToPrefab[instance] = prefab;
        }

        return instance;
    }

    public void Release(GameObject instance)
    {
        if (!instanceToPrefab.TryGetValue(instance, out GameObject prefab))
        {
            Destroy(instance); // object lạ, không rõ pool gốc -> huỷ cho an toàn
            return;
        }

        instance.SetActive(false);
        pools[prefab].Enqueue(instance);
    }

    public void Prewarm(GameObject prefab, int count)
    {
        var buffer = new List<GameObject>(count);
        for (int i = 0; i < count; i++)
        {
            GameObject instance = Instantiate(prefab, Vector3.zero, Quaternion.identity);
            instanceToPrefab[instance] = prefab;
            instance.SetActive(false);
            buffer.Add(instance);
        }

        if (!pools.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>();
            pools[prefab] = queue;
        }

        foreach (GameObject obj in buffer) queue.Enqueue(obj);
    }
}

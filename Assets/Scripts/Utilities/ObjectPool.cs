using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.Utilities
{
    public sealed class ObjectPool : MonoBehaviour
    {
        [SerializeField] private GameObject prefab;
        [SerializeField, Min(0)] private int prewarm = 8;
        [SerializeField, Min(1)] private int maxSize = 64;
        private readonly Queue<GameObject> available = new Queue<GameObject>();
        private readonly HashSet<GameObject> owned = new HashSet<GameObject>();

        private void Awake()
        {
            for (int i = 0; i < prewarm && i < maxSize; i++)
            {
                var instance = Create();
                if (instance != null) available.Enqueue(instance);
            }
        }

        private GameObject Create()
        {
            if (prefab == null || owned.Count >= maxSize) return null;
            GameObject instance = Instantiate(prefab, transform);
            instance.SetActive(false); owned.Add(instance);
            return instance;
        }

        public GameObject Get(Vector3 position, Quaternion rotation)
        {
            GameObject instance = null;
            while (available.Count > 0 && instance == null) instance = available.Dequeue();
            if (instance == null) instance = Create();
            if (instance == null) return null;
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.SetActive(true);
            return instance;
        }

        public void ReleaseAfter(GameObject instance, float delay)
        {
            if (instance == null || !owned.Contains(instance)) return;
            StartCoroutine(ReleaseAfterRoutine(instance, Mathf.Max(0.01f, delay)));
        }

        private IEnumerator ReleaseAfterRoutine(GameObject instance, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (instance) Release(instance);
        }

        public bool Release(GameObject instance)
        {
            if (instance == null || !owned.Contains(instance) || !instance.activeSelf) return false;
            instance.SetActive(false); instance.transform.SetParent(transform, false);
            available.Enqueue(instance); return true;
        }
    }
}
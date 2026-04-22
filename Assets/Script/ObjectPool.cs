using System.Collections;
using UnityEngine;
using System.Collections.Generic;

// 通用对象池：管理预制体的生成和回收
public class ObjectPool : MonoBehaviour
{
    [System.Serializable]
    public class PoolItem
    {
        public GameObject prefab; // 预制体
        public int initialSize = 10; // 初始池大小
    }

    public List<PoolItem> poolItems; // 所有需要池化的预制体
    private Dictionary<string, Queue<GameObject>> poolDictionary = new Dictionary<string, Queue<GameObject>>();

    private void Start()
    {
        // 初始化对象池
        foreach (var item in poolItems)
        {
            if (item.prefab == null) continue;
            string key = item.prefab.name;
            if (!poolDictionary.ContainsKey(key))
            {
                poolDictionary[key] = new Queue<GameObject>();
            }
            // 预生成初始数量的物体
            for (int i = 0; i < item.initialSize; i++)
            {
                GameObject obj = Instantiate(item.prefab);
                obj.SetActive(false);
                obj.name = key; // 统一名字，方便查找
                poolDictionary[key].Enqueue(obj);
            }
        }
    }

    // 从对象池获取物体
    public GameObject GetFromPool(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        string key = prefab.name;
        if (!poolDictionary.ContainsKey(key) || poolDictionary[key].Count == 0)
        {
            // 池里没有了，直接生成新的
            GameObject newObj = Instantiate(prefab, position, rotation);
            newObj.name = key;
            return newObj;
        }

        // 从池里取出
        GameObject obj = poolDictionary[key].Dequeue();
        obj.SetActive(true);
        obj.transform.position = position;
        obj.transform.rotation = rotation;
        return obj;
    }

    // 把物体放回对象池
    public void ReturnToPool(GameObject obj)
    {
        string key = obj.name;
        if (!poolDictionary.ContainsKey(key))
        {
            Destroy(obj);
            return;
        }
        obj.SetActive(false);
        poolDictionary[key].Enqueue(obj);
    }

    // 清空整个对象池
    public void ClearPool()
    {
        foreach (var queue in poolDictionary.Values)
        {
            while (queue.Count > 0)
            {
                GameObject obj = queue.Dequeue();
                if (obj != null) Destroy(obj);
            }
        }
        poolDictionary.Clear();
    }
}
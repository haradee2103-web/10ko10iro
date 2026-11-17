using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>ゴール。</summary>
    public class Goal : MonoBehaviour
    {
        Vector3 basePos;

        void Start() => basePos = transform.position;

        void Update()
        {
            transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 1.6f) * 0.12f);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    /// <summary>条件が全部そろうと床に沈んで開く扉。</summary>
    public class Door : MonoBehaviour
    {
        public List<MonoBehaviour> activators = new List<MonoBehaviour>();
        Vector3 closedPos;
        float height;

        void Start()
        {
            closedPos = transform.position;
            height = transform.lossyScale.y;
        }

        public bool IsOpen
        {
            get
            {
                if (activators.Count == 0) return false;
                foreach (var a in activators)
                    if (!(a is IActivator ia) || !ia.IsActive) return false;
                return true;
            }
        }

        bool wasOpen;

        void Update()
        {
            bool open = IsOpen;
            if (open && !wasOpen) Juice.DoorOpened(transform.position, transform.lossyScale);
            wasOpen = open;
            Vector3 target = open ? closedPos + Vector3.down * (height + 0.05f) : closedPos;
            transform.position = Vector3.MoveTowards(transform.position, target, 5f * Time.deltaTime);
        }
    }
}

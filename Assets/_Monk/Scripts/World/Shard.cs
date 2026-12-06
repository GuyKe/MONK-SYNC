using System.Collections;
using Monk.Core;
using Monk.Game;
using Monk.Locomotion;
using UnityEngine;

namespace Monk.World
{
    public class Shard : MonoBehaviour
    {
        public Vector3 velocity;
        private float _t;
        private void Update()
        {
            velocity += Vector3.down * 9.8f * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            transform.Rotate(300f * Time.deltaTime, 200f * Time.deltaTime, 0f);
            _t += Time.deltaTime;
            if (_t > 3f) Destroy(gameObject);
        }
    }
}

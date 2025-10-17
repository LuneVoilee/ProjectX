#region

using System.Collections.Generic;
using Tools.Extensions;
using UnityEngine;
using World.Map;

#endregion

[RequireComponent(typeof(BoxCollider))]
public class BoidsManager : StaticMono<BoidsManager>
{
    public int BoidsCount;
    public List<Boid> Boids;
    public GameObject BoidPrefab;

    public float BoidsRadius = 5f;
    public float SeparationWeight = 1f;
    public float CohesionWeight = 1f;
    public float AlignmentWeight = 1f;
    public float BoundaryWeight = 2f;
    public float BoundaryDistance = 10f; // 距离边界多远开始转向
    [HideInInspector] public BoxCollider Box;
    private Bounds m_Bounds;

    #region Public Methods

    /// <summary>
    /// 获取鱼群的中心位置
    /// </summary>
    public Vector3 GetBoidsCenter()
    {
        if (Boids == null || Boids.Count == 0)
            return Vector3.zero;

        var center = Vector3.zero;
        var validCount = 0;

        for (var i = 0; i < Boids.Count; i++)
        {
            if (Boids[i] != null)
            {
                center += Boids[i].transform.position;
                validCount++;
            }
        }

        return validCount > 0 ? center / validCount : Vector3.zero;
    }

    #endregion

    #region GameLoop

    private void Awake()
    {
        if (!TryGetComponent(out Box))
        {
            Debug.LogError("BoxCollider is missing");
            return;
        }

        m_Bounds = Box.bounds;
        Box.enabled = false;

        for (var i = 0; i < Instance.BoidsCount; i++)
        {
            var boidGO = Instantiate(BoidPrefab, Box.transform);
            if (!boidGO.TryGetComponentInChildren(out Boid boid))
            {
                boid = boidGO.AddComponent<Boid>();
            }

            boidGO.transform.position = m_Bounds.GetRandomPosition();

            Boids.Add(boid);
        }
    }

    private void Update()
    {
        Separation();
        Alignment();
        Cohesion();
        //BoundaryAvoidance();
    }

    #endregion


    private void Separation()
    {
        for (int i = 0; i < BoidsCount; i++)
        {
            var force = Vector3.zero;
            var neighbors = 0;

            for (int j = 0; j < BoidsCount; j++)
            {
                if (i == j) continue;
                var distance = Boids[i].transform.position - Boids[j].transform.position;
                var distanceSqr = distance.sqrMagnitude;

                if (distanceSqr < BoidsRadius * BoidsRadius && distanceSqr > 0.01f)
                {
                    force += distance / distanceSqr;
                    neighbors++;
                }
            }

            if (neighbors > 0)
            {
                force = force / neighbors * SeparationWeight;
                Debug.Log("分离力：" + force);
                Boids[i].Velocity += force;
            }
        }
    }

    private void Alignment()
    {
        for (var i = 0; i < BoidsCount; i++)
        {
            var averageVelocity = Vector3.zero;
            var neighborCount = 0;
            for (var j = 0; j < BoidsCount; j++)
            {
                var distance = Boids[j].transform.position - Boids[i].transform.position;
                if (distance.sqrMagnitude < BoidsRadius * BoidsRadius)
                {
                    averageVelocity += Boids[j].Velocity;
                    neighborCount++;
                }
            }

            if (neighborCount > 0)
            {
                averageVelocity = averageVelocity / neighborCount;
                var force = (averageVelocity - Boids[i].Velocity) * AlignmentWeight;
                Debug.Log("同向力：" + force);

                Boids[i].Velocity += force;
            }
        }
    }

    private void Cohesion()
    {
        for (var i = 0; i < BoidsCount; i++)
        {
            var force = Vector3.zero;
            var neighborCount = 0;
            for (var j = 0; j < BoidsCount; j++)
            {
                var distance = Boids[j].transform.position - Boids[i].transform.position;

                if (distance.sqrMagnitude < BoidsRadius * BoidsRadius)
                {
                    force += distance;
                    neighborCount++;
                }
            }

            if (neighborCount > 0)
            {
                force = force / neighborCount * CohesionWeight;
                Debug.Log("向心力：" + force);

                Boids[i].Velocity += force;
            }
        }
    }

    private void BoundaryAvoidance()
    {
        var min = m_Bounds.min;
        var max = m_Bounds.max;

        for (var i = 0; i < BoidsCount; i++)
        {
            var pos = Boids[i].transform.position;
            var force = Vector3.zero;

            // 检查 X 轴边界
            if (pos.x < min.x + BoundaryDistance)
            {
                force.x += (min.x + BoundaryDistance - pos.x) / BoundaryDistance;
            }
            else if (pos.x > max.x - BoundaryDistance)
            {
                force.x -= (pos.x - (max.x - BoundaryDistance)) / BoundaryDistance;
            }

            // 检查 Y 轴边界
            if (pos.y < min.y + BoundaryDistance)
            {
                force.y += (min.y + BoundaryDistance - pos.y) / BoundaryDistance;
            }
            else if (pos.y > max.y - BoundaryDistance)
            {
                force.y -= (pos.y - (max.y - BoundaryDistance)) / BoundaryDistance;
            }

            // 检查 Z 轴边界
            if (pos.z < min.z + BoundaryDistance)
            {
                force.z += (min.z + BoundaryDistance - pos.z) / BoundaryDistance;
            }
            else if (pos.z > max.z - BoundaryDistance)
            {
                force.z -= (pos.z - (max.z - BoundaryDistance)) / BoundaryDistance;
            }

            Boids[i].Velocity += force * BoundaryWeight;
        }
    }
}
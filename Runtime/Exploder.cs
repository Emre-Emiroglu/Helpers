using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Helpers.Runtime
{
    /// <summary>
    /// A class responsible for managing explosion effects on pieces in the game.
    /// It handles explosion force application and piece refreshment after the explosion.
    /// </summary>
    public sealed class Exploder : MonoBehaviour
    {
        #region Fields
        [Header("Explosion Settings")]
        [SerializeField] private PiecesFindingTypes findingType = PiecesFindingTypes.Physic;
        [SerializeField] private LayerMask pieceLayer = ~0;
        [SerializeField] private List<Rigidbody> pieces = new();
        [SerializeField] private Vector3 explosionPosOffset = Vector3.zero;
        [Range(0f, 100f)][SerializeField] private float radius = 1f;
        [Range(0f, 100f)][SerializeField] private float force = 2f;
        [Range(0f, 100f)][SerializeField] private float upwardModifier = .1f;
        [SerializeField] private ForceMode forceMode = ForceMode.Impulse;
        [Header("Refresh Settings")]
        [SerializeField] private RefreshTypes refreshType = RefreshTypes.NonSmooth;
        [Range(0f, 10f)][SerializeField] private float smoothDuration = 1f;
        private Vector3[] _poses;
        private Quaternion[] _rots;
#if UNITY_EDITOR
        [Header("Gizmo Settings")]
        [SerializeField] private bool useGizmo;
        [SerializeField] private Color gizmoColor = Color.red;
#endif
        #endregion

        #region Executes
        /// <summary>
        /// Initiates the explosion, applying explosion force to nearby pieces.
        /// </summary>
        public void Explode()
        {
            StopAllCoroutines();

            Vector3 explosionPos = transform.position + explosionPosOffset;

            if (findingType == PiecesFindingTypes.Physic)
                FindPiecesByPhysic(explosionPos);

            SetPosesAndRotations();

            SetPiecesPhysicActivation(true);

            pieces.ForEach(x => x.AddExplosionForce(force, explosionPos, radius, upwardModifier, forceMode));
        }
        
        /// <summary>
        /// Refreshes the positions and rotations of the pieces based on the specified refresh type.
        /// </summary>
        public void Refresh()
        {
            if (_poses == null || _rots == null || _poses.Length != pieces.Count)
            {
                Debug.LogWarning("Exploder: Refresh called before Explode, nothing to refresh.");
                return;
            }

            StopAllCoroutines();

            SetPiecesPhysicActivation(false);

            for (int i = 0; i < pieces.Count; i++)
            {
                Vector3 targetPos = _poses[i];
                Quaternion targetRot = _rots[i];

                Transform piece = pieces[i].transform;

                switch (refreshType)
                {
                    case RefreshTypes.NonSmooth:
                        piece.SetLocalPositionAndRotation(targetPos, targetRot);
                        break;
                    case RefreshTypes.Smooth:
                        StartCoroutine(SmoothRefresh(smoothDuration, piece, targetPos, targetRot));
                        break;
                }
            }
        }
        private void FindPiecesByPhysic(Vector3 explosionPos)
        {
            pieces = new List<Rigidbody>();

            Collider[] results = Physics.OverlapSphere(explosionPos, radius, pieceLayer);

            foreach (Collider result in results)
            {
                Rigidbody piece = result.attachedRigidbody;
                if (piece != null && !pieces.Contains(piece))
                    pieces.Add(piece);
            }

            if (pieces.Count == 0)
                Debug.Log("Pieces not found. Check LayerMask or radius");
        }
        private void SetPosesAndRotations()
        {
            _poses = new Vector3[pieces.Count];
            _rots = new Quaternion[pieces.Count];

            for (int i = 0; i < pieces.Count; i++)
            {
                _poses[i] = pieces[i].transform.localPosition;
                _rots[i] = pieces[i].transform.localRotation;
            }
        }
        private void SetPiecesPhysicActivation(bool isActive)
        {
            foreach (Rigidbody t in pieces)
            {
                t.isKinematic = !isActive;
                t.useGravity = isActive;
            }
        }
        private IEnumerator SmoothRefresh(float duration, Transform piece, Vector3 targetPos, Quaternion targetRot,
            Action refreshEnded = null)
        {
            if (duration <= 0f)
            {
                piece.SetLocalPositionAndRotation(targetPos, targetRot);
                refreshEnded?.Invoke();
                yield break;
            }

            float t = 0f;

            Vector3 oldPos = piece.transform.localPosition;
            Quaternion oldRot = piece.transform.localRotation;

            while (t < duration)
            {
                t += Time.deltaTime;

                piece.transform.localPosition = Vector3.Lerp(oldPos, targetPos, t / duration);
                piece.transform.localRotation = Quaternion.Lerp(oldRot, targetRot, t / duration);

                yield return null;
            }

            refreshEnded?.Invoke();
        }
        #endregion

        #region Gizmo
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!useGizmo)
                return;

            Gizmos.color = gizmoColor;
            Gizmos.DrawWireSphere(transform.position + explosionPosOffset, radius);
        }
#endif
        #endregion
    }
}
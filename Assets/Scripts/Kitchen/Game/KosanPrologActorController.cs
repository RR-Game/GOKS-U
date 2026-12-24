using System;
using System.Collections;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
    /// <summary>
    /// Controls Pak Budi's opening scene in KosanPlayer at prologStep == 0:
    /// pauses player movement, faces player & Pak Budi toward each other, plays the
    /// opening dialogue via CozyDialogueUI, then walks Pak Budi to Door_BackToTown and exits.
    /// </summary>
    public class KosanPrologActorController : MonoBehaviour
    {
        private static readonly int HashIsWalking = Animator.StringToHash("IsWalking");
        private static readonly int HashIsSitting = Animator.StringToHash("IsSitting");
        private static readonly int HashIsCarrying = Animator.StringToHash("IsCarrying");

        [Header("Scene References")]
        [SerializeField] private Transform exitDoorTarget;
        [SerializeField, Min(0.5f)] private float walkSpeed = 1.85f;
        [SerializeField, Min(2f)] private float turnSpeed = 10f;

        private Animator _animator;
        private bool _sequenceStarted;
        private bool _playerWasLocked;
        private IsometricCharacterController _lockedPlayer;

        private void Awake()
        {
            _animator = GetComponentInChildren<Animator>();

            if (GameSessionManager.Instance != null && !ShouldPlayPakBudiIntro(GameSessionManager.Instance))
            {
                gameObject.SetActive(false);
                return;
            }

            BlobShadowFollower.AttachIfMissing(transform, 0.92f, 0.025f);
            if (GameSessionManager.Instance == null)
            {
                SetVisualsVisible(false);
            }
        }

        private IEnumerator Start()
        {
            // Wait a moment for GameSessionManager & PersistentPlayer spawn/teleport to finish
            float timeout = 1.5f;
            while (timeout > 0f)
            {
                GameSessionManager gsm = GameSessionManager.Instance;
                IsometricCharacterController p = FindPlayer();
                if (gsm != null && !gsm.IsTransitioning && p != null)
                {
                    break;
                }
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            // Give 1 extra frame so TeleportPlayerToPendingSpawn is settled
            yield return null;

            GameSessionManager session = GameSessionManager.Instance;
            if (!ShouldPlayPakBudiIntro(session))
            {
                gameObject.SetActive(false);
                yield break;
            }

            SetVisualsVisible(true);
            if (_sequenceStarted) yield break;
            _sequenceStarted = true;
            StartCoroutine(RunOpeningSequence());
        }

        private void OnDisable()
        {
            RestorePlayerControl();
        }

        private IEnumerator RunOpeningSequence()
        {
            IsometricCharacterController player = FindPlayer();
            if (player != null)
            {
                _lockedPlayer = player;
                _playerWasLocked = player.enabled;
                player.enabled = false;

                FaceEachOther(player.transform, transform);
            }

            SetWalkingAnim(false);

            bool dialogueFinished = false;
            DialogueLine[] lines = PrologObjectiveManager.BuildDefaultPakBudiLines();
            CozyDialogueUI.GetOrCreate().ShowSequence(lines, () => dialogueFinished = true);

            while (!dialogueFinished)
            {
                yield return null;
            }

            Transform door = ResolveExitDoor();
            if (door != null)
            {
                Vector3 dest = new Vector3(door.position.x, transform.position.y, door.position.z);
                SetWalkingAnim(true);

                float safetyTimer = 6f;
                while (safetyTimer > 0f)
                {
                    Vector3 toDest = dest - transform.position;
                    toDest.y = 0f;
                    float dist = toDest.magnitude;
                    if (dist <= 0.14f) break;

                    Vector3 dir = toDest / dist;
                    Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);
                    transform.position += dir * (walkSpeed * Time.deltaTime);

                    safetyTimer -= Time.deltaTime;
                    yield return null;
                }
            }

            SetWalkingAnim(false);
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.doorTransition);

            RestorePlayerControl();
            PrologObjectiveManager.GetOrCreate().CompleteIntroDialogueStep();
            gameObject.SetActive(false);
        }

        private Transform ResolveExitDoor()
        {
            if (exitDoorTarget != null) return exitDoorTarget;
            GameObject doorGo = GameObject.Find("Door_BackToTown");
            return doorGo != null ? doorGo.transform : null;
        }

        private static IsometricCharacterController FindPlayer()
        {
            if (PersistentPlayer.Instance != null)
            {
                IsometricCharacterController c = PersistentPlayer.Instance.GetComponent<IsometricCharacterController>();
                if (c != null) return c;
            }
            return FindAnyObjectByType<IsometricCharacterController>();
        }

        private static void FaceEachOther(Transform a, Transform b)
        {
            if (a == null || b == null) return;
            Vector3 ab = b.position - a.position;
            ab.y = 0f;
            if (ab.sqrMagnitude > 0.001f)
            {
                a.rotation = Quaternion.LookRotation(ab.normalized, Vector3.up);
                b.rotation = Quaternion.LookRotation((-ab).normalized, Vector3.up);
            }
        }

        private void RestorePlayerControl()
        {
            if (_lockedPlayer != null && _playerWasLocked)
            {
                _lockedPlayer.enabled = true;
            }
            _playerWasLocked = false;
            _lockedPlayer = null;
        }

        private static bool ShouldPlayPakBudiIntro(GameSessionManager session)
        {
            if (session == null || session.CurrentData == null) return false;

            GameSaveData data = session.CurrentData;
            if (data.completedChapterIds != null)
            {
                for (int i = 0; i < data.completedChapterIds.Count; i++)
                {
                    if (string.Equals(data.completedChapterIds[i], "Chapter0_Prolog", StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                }
            }

            if (!string.IsNullOrEmpty(data.activeChapterId) &&
                !string.Equals(data.activeChapterId, "Chapter0_Prolog", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return data.activeStepIndex == 0 && data.prologStep == 0;
        }

        private void SetVisualsVisible(bool visible)
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].enabled = visible;
                }
            }
        }

        private void SetWalkingAnim(bool walking)
        {
            if (_animator == null) return;
            _animator.SetBool(HashIsWalking, walking);
            _animator.SetBool(HashIsSitting, false);
            _animator.SetBool(HashIsCarrying, false);
        }
    }
}

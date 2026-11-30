using System.Collections;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class OxygenDeathHandler : MonoBehaviour
{
    [Header("Посилання")]
    [SerializeField] private FirstPersonController playerController;
    [SerializeField] private PlayerPickup playerPickup;
    [Tooltip("Чорний UI Image на весь екран у Canvas (Alpha = 0, Raycast Target вимкнено)")]
    [SerializeField] private Image fadeImage;

    [Header("Анімація смерті")]
    [SerializeField] private float fadeAndTiltDuration = 2.2f;
    [Tooltip("Кут погляду вгору (у Unity від'ємний X — це вгору)")]
    [SerializeField] private float lookUpPitch = -75f;
    [SerializeField] private float blackScreenHoldDuration = 2f;

    [Header("Точка респавну після перезапуску")]
    [Tooltip("Увімкни, якщо координати зі скріншота зняті з MainCamera (як у кат-сцені). Вимкни, якщо з PlayerCapsule")]
    [SerializeField] private bool coordsAreCameraLocal = true;
    [SerializeField] private Vector3 respawnPos = new Vector3(-0.391135f, 1.23497f, -0.6175742f);
    [SerializeField] private Vector3 respawnRot = new Vector3(1.603f, -31.309f, 0f);

    private static bool _respawnAfterDeath = false;
    public static bool ShouldSkipIntro => _respawnAfterDeath;

    private bool _isDying = false;

    private void Start()
    {
        if (fadeImage != null)
        {
            fadeImage.color = new Color(0f, 0f, 0f, 0f);
            fadeImage.raycastTarget = false;
            fadeImage.gameObject.SetActive(false);
        }

        if (_respawnAfterDeath)
        {
            ApplyRespawnTransform();
            StartCoroutine(ResetRespawnFlagNextFrame());
        }
    }

    private IEnumerator ResetRespawnFlagNextFrame()
    {
        yield return null;
        _respawnAfterDeath = false;
    }

    public void TriggerDrowningDeath()
    {
        if (_isDying) return;
        _isDying = true;
        StartCoroutine(DrowningDeathRoutine());
    }

    private IEnumerator DrowningDeathRoutine()
    {
        if (playerPickup != null)
            playerPickup.enabled = false;

        CharacterController cc = playerController != null ? playerController.GetComponent<CharacterController>() : null;
        Transform camRoot = playerController != null ? playerController.CinemachineCameraTarget.transform : null;

        if (playerController != null)
            playerController.enabled = false;
        if (cc != null)
            cc.enabled = false;

        // Гарантовано вмикаємо панель затемнення поверх усього UI
        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);
            fadeImage.enabled = true;
            fadeImage.transform.SetAsLastSibling();
            fadeImage.color = new Color(0f, 0f, 0f, 0f);
        }

        Quaternion startCamRot = camRoot != null ? camRoot.localRotation : Quaternion.identity;
        Quaternion targetCamRot = Quaternion.Euler(lookUpPitch, 0f, 0f);

        float elapsed = 0f;
        while (elapsed < fadeAndTiltDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeAndTiltDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            if (camRoot != null)
                camRoot.localRotation = Quaternion.Slerp(startCamRot, targetCamRot, smoothT);

            if (fadeImage != null)
                fadeImage.color = new Color(0f, 0f, 0f, smoothT);

            yield return null;
        }

        if (camRoot != null)
            camRoot.localRotation = targetCamRot;

        if (fadeImage != null)
            fadeImage.color = new Color(0f, 0f, 0f, 1f);

        // Тримаємо чорний екран 2 секунди
        yield return new WaitForSeconds(blackScreenHoldDuration);

        _respawnAfterDeath = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void ApplyRespawnTransform()
    {
        if (playerController == null) return;

        CharacterController cc = playerController.GetComponent<CharacterController>();
        Transform playerTr = playerController.transform;
        Transform camRoot = playerController.CinemachineCameraTarget.transform;

        if (cc != null) cc.enabled = false;

        if (coordsAreCameraLocal && camRoot != null)
        {
            playerTr.localPosition = respawnPos - new Vector3(0f, camRoot.localPosition.y, 0f);
            playerTr.localRotation = Quaternion.Euler(0f, respawnRot.y, 0f);
            camRoot.localRotation = Quaternion.Euler(respawnRot.x, 0f, 0f);
        }
        else
        {
            playerTr.localPosition = respawnPos;
            playerTr.localRotation = Quaternion.Euler(0f, respawnRot.y, 0f);
            if (camRoot != null)
                camRoot.localRotation = Quaternion.Euler(respawnRot.x, 0f, 0f);
        }

        Physics.SyncTransforms();
        playerController.SyncRotationFromTransforms();

        if (cc != null) cc.enabled = true;
    }
}
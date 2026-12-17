using System.Collections;
using UnityEngine;

/// <summary>
/// Gerencia corrida, aceleração progressiva, gravidade, pulo (com Jump Buffer e Coyote Time),
/// slide (com redução de hitbox e fast-fall), troca de faixa, Floating Origin e áudio de passos.
/// </summary>
public class PlayerMovement : MonoBehaviour
{
    public struct Config
    {
        public float speed;
        public float jumpForce;
        public float gravity;
        public bool allowMovement;
        public float slideDuration;
        public float slideHeightMultiplier;
        public float jumpBufferDuration;
        public float coyoteTimeDuration;
        public float speedIncreaseAmount;
        public float speedIncreaseInterval;
        public float maxSpeed;
        public float minFootstepPitch;
        public float maxFootstepPitch;
        public float speedBoostFootstepPitch;
    }

    private static readonly int AnimSpeedHash = Animator.StringToHash("Speed");
    private static readonly int AnimJumpHash = Animator.StringToHash("Jump");
    private static readonly int AnimSliderHash = Animator.StringToHash("Slider");

    private CharacterController characterController;
    private Animator animator;
    private CameraController cameraController;
    private LaneController laneController;
    private AudioSource audioSource;

    private Config cfg;
    private float baseSpeed;
    private float verticalVelocity;
    private float startZPosition;
    private float accumulatedDistanceOffset;
    private float nextSpeedIncreaseTime;

    private bool allowMovement = true;
    private bool isSliding = false;
    private float originalControllerHeight;
    private Vector3 originalControllerCenter;
    private Coroutine slideCoroutine;

    private float jumpBufferTimer;
    private float coyoteTimer;

    public bool IsSliding => isSliding;
    public bool AllowMovement => allowMovement;
    public float BaseSpeed => baseSpeed;
    public float MaxSpeed => cfg.maxSpeed;
    public float DistanceTravelled => accumulatedDistanceOffset + Mathf.Abs(transform.position.z - startZPosition);

    public void Configure(
        Config config,
        CharacterController cc,
        Animator anim,
        CameraController cam,
        LaneController lane,
        AudioSource audio)
    {
        cfg = config;
        characterController = cc;
        animator = anim;
        cameraController = cam;
        laneController = lane;
        audioSource = audio;

        if (characterController != null)
        {
            originalControllerHeight = characterController.height;
            originalControllerCenter = characterController.center;
        }

        allowMovement = cfg.allowMovement;
        baseSpeed = cfg.speed;
        startZPosition = transform.position.z;
        accumulatedDistanceOffset = 0f;
        nextSpeedIncreaseTime = Time.time + cfg.speedIncreaseInterval;
    }

    public void ResetStartPosition()
    {
        startZPosition = transform.position.z;
    }

    public void SetMovementAllowed(bool allowed)
    {
        allowMovement = allowed;
        if (allowed)
        {
            accumulatedDistanceOffset = 0f;
            startZPosition = transform.position.z;
            nextSpeedIncreaseTime = Time.time + cfg.speedIncreaseInterval;
        }
        else
        {
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            StopIdleFeedback();
        }
    }

    public void StopMovement()
    {
        allowMovement = false;
        StopIdleFeedback();
    }

    public void ApplyOriginShift(Vector3 shift)
    {
        accumulatedDistanceOffset += Mathf.Abs(transform.position.z - startZPosition);

        if (characterController != null)
        {
            bool wasEnabled = characterController.enabled;
            characterController.enabled = false;
            transform.position += shift;
            characterController.enabled = wasEnabled;
        }
        else
        {
            transform.position += shift;
        }

        startZPosition = transform.position.z;
    }

    public void AdvanceSpeedStep()
    {
        baseSpeed = Mathf.Min(baseSpeed + cfg.speedIncreaseAmount, cfg.maxSpeed);
    }

    public void TickMovement(bool isDead, float speedMultiplier, bool hasSpeedBoost)
    {
        if (characterController == null || cameraController == null) return;

        if (!allowMovement || isDead)
        {
            StopIdleFeedback();
            return;
        }

        if (animator != null) animator.SetFloat(AnimSpeedHash, 1f);
        UpdateFootstepAudio(hasSpeedBoost);

        Vector3 cameraForward = cameraController.GetCameraForwardDirection();
        Vector3 forwardVelocity = cameraForward * (baseSpeed * speedMultiplier);
        Vector3 horizontalVelocity = laneController != null
            ? laneController.CalculateLaneMovement(transform.position)
            : Vector3.zero;

        UpdateGravityAndJump();
        Vector3 verticalVelocityVector = Vector3.up * verticalVelocity;

        characterController.Move((forwardVelocity + horizontalVelocity + verticalVelocityVector) * Time.deltaTime);

        if (Time.time >= nextSpeedIncreaseTime)
        {
            AdvanceSpeedStep();
            nextSpeedIncreaseTime = Time.time + cfg.speedIncreaseInterval;
        }
    }

    public void RequestHorizontalMove(int currX)
    {
        if (cameraController == null || laneController == null) return;

        Vector3 cameraRight = cameraController.GetCameraRightDirection();
        float dotProduct = Vector3.Dot(cameraRight, Vector3.right);
        int direction = currX < 0
            ? (dotProduct > 0f ? -1 : 1)
            : (dotProduct > 0f ? 1 : -1);

        laneController.MoveLane(direction);
    }

    public void RequestJump()
    {
        jumpBufferTimer = cfg.jumpBufferDuration;
        if (characterController != null && (characterController.isGrounded || coyoteTimer > 0f))
            ExecuteJump();
    }

    public void RequestSlide(bool isDead)
    {
        if (isDead || !allowMovement) return;

        jumpBufferTimer = 0f;

        if (characterController != null && !characterController.isGrounded && verticalVelocity > -cfg.jumpForce * 1.4f)
            verticalVelocity = -cfg.jumpForce * 1.4f;

        if (isSliding) return;

        if (slideCoroutine != null) StopCoroutine(slideCoroutine);
        slideCoroutine = StartCoroutine(SlideCoroutine());
    }

    private void UpdateGravityAndJump()
    {
        if (characterController.isGrounded)
        {
            coyoteTimer = cfg.coyoteTimeDuration;
            if (verticalVelocity < 0f) verticalVelocity = -2f;
        }
        else
        {
            coyoteTimer = Mathf.Max(0f, coyoteTimer - Time.deltaTime);
            verticalVelocity -= cfg.gravity * Time.deltaTime;
        }

        if (jumpBufferTimer > 0f)
        {
            jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);
            if (characterController.isGrounded || coyoteTimer > 0f)
                ExecuteJump();
        }
    }

    private void ExecuteJump()
    {
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;

        if (isSliding) EndSlide();
        verticalVelocity = cfg.jumpForce;

        if (animator != null)
        {
            animator.ResetTrigger(AnimSliderHash);
            animator.SetTrigger(AnimJumpHash);
        }
    }

    private IEnumerator SlideCoroutine()
    {
        isSliding = true;
        if (animator != null)
        {
            animator.ResetTrigger(AnimJumpHash);
            animator.SetTrigger(AnimSliderHash);
        }

        if (characterController != null && originalControllerHeight > 0f)
        {
            float newHeight = originalControllerHeight * cfg.slideHeightMultiplier;
            float heightDiff = originalControllerHeight - newHeight;
            characterController.height = newHeight;
            characterController.center = new Vector3(
                originalControllerCenter.x,
                originalControllerCenter.y - (heightDiff * 0.5f),
                originalControllerCenter.z
            );
        }

        yield return new WaitForSeconds(cfg.slideDuration);
        EndSlide();
    }

    private void EndSlide()
    {
        if (slideCoroutine != null)
        {
            StopCoroutine(slideCoroutine);
            slideCoroutine = null;
        }

        if (characterController != null && originalControllerHeight > 0f)
        {
            characterController.height = originalControllerHeight;
            characterController.center = originalControllerCenter;
        }

        isSliding = false;
    }

    private void UpdateFootstepAudio(bool hasSpeedBoost)
    {
        if (audioSource == null) return;

        float speedRatio = cfg.maxSpeed > cfg.speed
            ? Mathf.Clamp01((baseSpeed - cfg.speed) / (cfg.maxSpeed - cfg.speed))
            : 0f;
        float targetPitch = Mathf.Lerp(cfg.minFootstepPitch, cfg.maxFootstepPitch, speedRatio);
        if (hasSpeedBoost)
            targetPitch = Mathf.Max(targetPitch, cfg.speedBoostFootstepPitch);

        audioSource.pitch = Mathf.Lerp(audioSource.pitch, targetPitch, Time.deltaTime * 6f);
        if (!audioSource.isPlaying) audioSource.Play();
    }

    private void StopIdleFeedback()
    {
        if (animator != null) animator.SetFloat(AnimSpeedHash, 0f);
        if (audioSource != null && audioSource.isPlaying) audioSource.Stop();
    }
}

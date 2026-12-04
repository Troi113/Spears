using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Moves the player with physics, throws spears and reacts to hazards and pickups
public class PlayerController : MonoBehaviour
{
    public float speed = 7.0f;
    public float jumpForce = 8.5f;
    public float gravityModifier = 2.0f;
    public float dashSpeed = 16.0f;
    public float dashTime = 0.15f;
    public float dashCooldown = 1.2f;
    public float throwCooldown = 0.35f;
    public float knockbackForce = 9.0f;
    public float invincibleTime = 1.2f;
    public int gemPointValue = 50;
    public int heartBonusPoints = 25;

    public bool isOnGround = true;
    public bool isInvincible;

    public ObjectPool spearPool;
    public Transform throwPoint;
    public GameObject heldSpear;
    public GameObject aimReticle;
    public Renderer[] bodyRenderers;

    public ParticleSystem hurtParticle;
    public ParticleSystem gemParticle;
    public ParticleSystem heartParticle;
    public ParticleSystem checkpointParticle;
    public ParticleSystem winParticle;

    public AudioClip jumpSound;
    public AudioClip throwSound;
    public AudioClip hurtSound;
    public AudioClip gemSound;
    public AudioClip heartSound;
    public AudioClip checkpointSound;

    private Rigidbody playerRb;
    private AudioSource playerAudio;
    private GameManager gameManager;
    private float horizontalInput;
    private float verticalInput;
    private Vector3 aimDirection = Vector3.forward;
    private Vector3 aimPosition;
    private Vector3 dashDirection;
    private Vector3 groundNormal = Vector3.up;
    private Vector3 platformVelocity;
    private bool isDashing;
    private bool canDash = true;
    private bool canThrow = true;
    private bool isKnockedBack;

    // Start is called before the first frame update
    void Start()
    {
        playerRb = GetComponent<Rigidbody>();
        playerAudio = GetComponent<AudioSource>();
        gameManager = GameObject.Find("Game Manager").GetComponent<GameManager>();
    }

    // Update is called once per frame
    void Update()
    {
        if (!gameManager.isGameActive)
        {
            horizontalInput = 0;
            verticalInput = 0;
            return;
        }

        // GetAxisRaw is used so the player stops the moment the key is released
        horizontalInput = Input.GetAxisRaw("Horizontal");
        verticalInput = Input.GetAxisRaw("Vertical");

        AimAtMouse();

        // Jump
        if (Input.GetKeyDown(KeyCode.Space) && isOnGround)
        {
            playerRb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            isOnGround = false;
            playerAudio.PlayOneShot(jumpSound, 1.0f);
        }

        // Dash
        if (Input.GetKeyDown(KeyCode.LeftShift) && canDash)
        {
            StartCoroutine(DashRoutine());
        }

        // Throw a spear
        if ((Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E)) && canThrow)
        {
            ThrowSpear();
        }
    }

    // Physics movement belongs in FixedUpdate
    void FixedUpdate()
    {
        // Extra gravity makes the jump feel less floaty
        playerRb.AddForce(Physics.gravity * (gravityModifier - 1), ForceMode.Acceleration);

        if (!gameManager.isGameActive)
        {
            playerRb.linearVelocity = new Vector3(0, playerRb.linearVelocity.y, 0);
            return;
        }

        if (!isKnockedBack)
        {
            MovePlayer();
        }
    }

    // Move by setting the Rigidbody velocity from the player's input
    void MovePlayer()
    {
        Vector3 moveDirection = new Vector3(horizontalInput, 0, verticalInput);
        if (moveDirection.magnitude > 1)
        {
            moveDirection.Normalize();
        }

        Vector3 moveVelocity = moveDirection * speed + platformVelocity;
        if (isDashing)
        {
            moveVelocity = dashDirection * dashSpeed;
        }

        playerRb.linearVelocity = new Vector3(moveVelocity.x, playerRb.linearVelocity.y, moveVelocity.z);
        playerRb.MoveRotation(Quaternion.LookRotation(aimDirection));
    }

    // Turn the player toward the point on the ground under the mouse
    void AimAtMouse()
    {
        Plane aimPlane = new Plane(Vector3.up, throwPoint.position);
        Ray mouseRay = Camera.main.ScreenPointToRay(Input.mousePosition);
        float distance;

        if (aimPlane.Raycast(mouseRay, out distance))
        {
            aimPosition = mouseRay.GetPoint(distance);
            Vector3 lookDirection = aimPosition - transform.position;
            lookDirection.y = 0;

            if (lookDirection.magnitude > 0.2f)
            {
                aimDirection = lookDirection.normalized;
            }
        }
    }

    // Keep the aim marker under the mouse
    void LateUpdate()
    {
        aimReticle.transform.position = new Vector3(aimPosition.x, transform.position.y - 0.9f, aimPosition.z);
        aimReticle.transform.rotation = Quaternion.identity;
    }

    void ThrowSpear()
    {
        GameObject spear = spearPool.GetPooledObject();
        if (spear != null)
        {
            // Follow the slope of the ground so spears fly parallel to ramps
            Vector3 throwDirection = Vector3.ProjectOnPlane(aimDirection, groundNormal).normalized;
            spear.transform.position = throwPoint.position;
            spear.transform.rotation = Quaternion.LookRotation(throwDirection);
            spear.SetActive(true);

            playerAudio.PlayOneShot(throwSound, 1.0f);
            StartCoroutine(ThrowCooldownRoutine());
        }
    }

    IEnumerator ThrowCooldownRoutine()
    {
        canThrow = false;
        heldSpear.SetActive(false);
        yield return new WaitForSeconds(throwCooldown);
        heldSpear.SetActive(true);
        canThrow = true;
    }

    IEnumerator DashRoutine()
    {
        Vector3 moveDirection = new Vector3(horizontalInput, 0, verticalInput);
        if (moveDirection.magnitude > 0.1f)
        {
            dashDirection = moveDirection.normalized;
        }
        else
        {
            dashDirection = aimDirection;
        }

        canDash = false;
        isDashing = true;
        gameManager.UpdateDash(false);
        yield return new WaitForSeconds(dashTime);
        isDashing = false;
        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
        gameManager.UpdateDash(true);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Hazard"))
        {
            TakeDamage(collision.gameObject.transform.position);
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("Platform"))
        {
            // Only count it as ground if we are standing on top of it
            if (collision.contacts[0].normal.y > 0.5f)
            {
                isOnGround = true;
                groundNormal = collision.contacts[0].normal;
            }

            // Ride along with moving platforms
            if (collision.gameObject.CompareTag("Platform"))
            {
                platformVelocity = collision.gameObject.GetComponent<MoveBackAndForth>().velocity;
            }
        }
        else if (collision.gameObject.CompareTag("Hazard"))
        {
            TakeDamage(collision.gameObject.transform.position);
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("Platform"))
        {
            isOnGround = false;
            platformVelocity = Vector3.zero;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Gem"))
        {
            gameManager.CollectGem(gemPointValue);
            Instantiate(gemParticle, other.transform.position, gemParticle.transform.rotation);
            playerAudio.PlayOneShot(gemSound, 1.0f);
            Destroy(other.gameObject);
        }
        else if (other.CompareTag("Heart"))
        {
            // A heart heals, or gives bonus points if health is already full
            if (MainManager.Instance.health < MainManager.Instance.maxHealth)
            {
                gameManager.UpdateHealth(1);
            }
            else
            {
                gameManager.UpdateScore(heartBonusPoints);
            }
            Instantiate(heartParticle, other.transform.position, heartParticle.transform.rotation);
            playerAudio.PlayOneShot(heartSound, 1.0f);
            Destroy(other.gameObject);
        }
        else if (other.CompareTag("Checkpoint"))
        {
            Checkpoint checkpoint = other.GetComponent<Checkpoint>();
            if (!checkpoint.isActivated)
            {
                checkpoint.Activate();
                gameManager.SetCheckpoint(checkpoint.respawnPoint.position);
                Instantiate(checkpointParticle, checkpoint.flag.transform.position, checkpointParticle.transform.rotation);
                playerAudio.PlayOneShot(checkpointSound, 1.0f);
            }
        }
        else if (other.CompareTag("Goal") && gameManager.isGameActive)
        {
            Instantiate(winParticle, other.transform.position + Vector3.up * 1.5f, winParticle.transform.rotation);
            gameManager.LevelComplete();
        }
        else if (other.CompareTag("FallZone") && gameManager.isGameActive)
        {
            FallOffCourse();
        }
        else if (other.CompareTag("Hazard"))
        {
            TakeDamage(other.transform.position);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Hazard"))
        {
            TakeDamage(other.transform.position);
        }
    }

    // Lose health and get pushed away from whatever hurt us
    void TakeDamage(Vector3 hazardPosition)
    {
        if (isInvincible || !gameManager.isGameActive)
        {
            return;
        }

        Instantiate(hurtParticle, transform.position, hurtParticle.transform.rotation);
        playerAudio.PlayOneShot(hurtSound, 1.0f);
        gameManager.UpdateHealth(-1);

        if (gameManager.isGameActive)
        {
            Vector3 awayFromHazard = transform.position - hazardPosition;
            awayFromHazard.y = 0;
            playerRb.linearVelocity = Vector3.zero;
            playerRb.AddForce(awayFromHazard.normalized * knockbackForce + Vector3.up * 4, ForceMode.Impulse);
            StartCoroutine(KnockbackRoutine());
            StartCoroutine(InvincibleRoutine());
        }
    }

    // Falling costs health and sends the player back to the last checkpoint
    void FallOffCourse()
    {
        Instantiate(hurtParticle, transform.position, hurtParticle.transform.rotation);
        playerAudio.PlayOneShot(hurtSound, 1.0f);
        gameManager.UpdateHealth(-1);

        if (gameManager.isGameActive)
        {
            playerRb.linearVelocity = Vector3.zero;
            playerRb.position = gameManager.respawnPosition;
            transform.position = gameManager.respawnPosition;
            StartCoroutine(InvincibleRoutine());
        }
    }

    // Let the knockback push the player before giving control back
    IEnumerator KnockbackRoutine()
    {
        isKnockedBack = true;
        yield return new WaitForSeconds(0.3f);
        isKnockedBack = false;
    }

    // Blink while invincible so the player can see they are safe for a moment
    IEnumerator InvincibleRoutine()
    {
        isInvincible = true;
        float timer = 0;
        bool isVisible = true;

        while (timer < invincibleTime)
        {
            isVisible = !isVisible;
            SetBodyVisible(isVisible);
            yield return new WaitForSeconds(0.1f);
            timer += 0.1f;
        }

        SetBodyVisible(true);
        isInvincible = false;
    }

    void SetBodyVisible(bool isVisible)
    {
        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            bodyRenderers[i].enabled = isVisible;
        }
    }
}

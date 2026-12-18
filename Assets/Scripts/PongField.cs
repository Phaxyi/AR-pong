// Claude
using UnityEngine;

// The play space, in the tracked image's frame: origin = image centre,
// x = right, y = up (world up), z = out of the wall towards the player.
public class PongField : MonoBehaviour
{
	[SerializeField] private PongBall ballPrefab;
	[SerializeField] private Transform field;
	[SerializeField] private AudioClip hitClip;
	[SerializeField] private AudioClip bounceClip;

	[Header("Floor & false ceiling")]
	[SerializeField] private float ceilingHeight = 2.2f;  // false ceiling this far above the detected floor (m): the real one is out of reach
	[SerializeField] private float ceilingWidth = 4f;     // width of the glowing ceiling marker (m)
	[SerializeField] private Transform ceilingMarker;      // shiny quad placed at the false ceiling

	// Paddle split into segments, bottom to top. The segment hit fixes the outgoing angle (degrees off straight-back),
	// whatever the incoming angle was. Centre segments return straight back. Angle values are my approximation.
	[Header("Pong")]
	[SerializeField] private Vector2 allowedCamDist = new(1.5f, 2.5f);
	[SerializeField] private float[] segmentAngles = { -60f, -40f, -20f, 0f, 0f, 20f, 40f, 60f };
	[SerializeField] private int[] speedUpHits = { 4, 12 };  	// volleys where the arcade sped the ball up
	[SerializeField] private float speedUpFactor = 1.3f;     	// speed multiplier at each of those volwleys
	[SerializeField] private float angleBoost = 1.15f;        	// return angles also widen at those volleys
	[SerializeField] private float hitSpeedUp = 0.075f;
	[SerializeField] private float AISpeed = 1.2f;
	[SerializeField, Range(0f, 1f)] private float AIAimError = 0.8f;   // AI aims off the ball by up to this fraction of its paddle half-height
	[SerializeField] private float hitOffset = 0.4f;
	[SerializeField] private float followSpeed = 2f;

	private Game game;
	private Transform camTrans;
	private Paddle plrPaddle, AIPaddle;
	private AudioSource audioSource;
	
	private PongBall ball;
	private float serveTimer;
	private float currBallSpeed = 1.5f;
	private float angleScale = 1f;
	private FloorDetector floorDetector;
	private float floorY, ceilingY;   	// in field space: y = 0 is the poster's centre
	private float AIAimOffset;   		// current AI aim error, re-rolled after each player return (not every frame)

	private void Awake()
	{
		game = GetComponent<Game>();
		audioSource = GetComponent<AudioSource>();
		floorDetector = GetComponent<FloorDetector>();

		plrPaddle = field.Find("PlayerPaddle").GetComponent<Paddle>();
		AIPaddle = field.Find("AIPaddle").GetComponent<Paddle>();
	}

	public void Begin(Transform image, Camera camera)
	{
		camTrans = camera.transform;
		currBallSpeed = 1f;
		angleScale = 1f;

		field.gameObject.SetActive(true);

		PlaceOnWall(image);
		SetBounds();
		SpawnObjects();
		FirstServe();
		RollAIAimOffset();
	}

	private void Stop()
	{
		field.gameObject.SetActive(false);

		Destroy(ball.gameObject);
		game.StopGame();
	}

	// Floor from AR plane detection, ceiling a fixed height above it. Snapshot at the start so plane refinements don't move the play space.
	private void SetBounds()
	{
		// world floor height -> the field's own vertical axis (identical unless the poster is tilted)
		floorY = (floorDetector.FloorY - field.position.y) / Mathf.Max(field.up.y, 0.1f);
		ceilingY = floorY + ceilingHeight;

		if (ceilingMarker == null) return;
		float length = allowedCamDist.y + 0.5f;   // from the wall to a bit past the farthest the player can stand
		ceilingMarker.localPosition = new Vector3(0f, ceilingY, length * 0.5f);
		ceilingMarker.localRotation = Quaternion.Euler(90f, 0f, 0f);   // lies flat, facing down
		ceilingMarker.localScale = new Vector3(ceilingWidth, length, 1f);
	}

	// Snapshot the image's pose (it is stationary), so tracking jitter doesn't shake the game.
	private void PlaceOnWall(Transform image)
	{
		// image normal is its +Y; flip it towards the player
		Vector3 normal = image.up;
		if (Vector3.Dot(normal, camTrans.position - image.position) < 0f) normal = -normal;

		// take "up" from the world so a tilted poster still plays level
		Vector3 up = Vector3.ProjectOnPlane(Vector3.up, normal);
		if (up.sqrMagnitude < 1e-4f) up = Vector3.ProjectOnPlane(image.forward, normal);

		field.SetPositionAndRotation(image.position, Quaternion.LookRotation(normal, up.normalized));
	}

	private void SpawnObjects()
	{
		ball = Instantiate(ballPrefab, field);

		plrPaddle.transform.localRotation = Quaternion.identity;
		AIPaddle.transform.localRotation = Quaternion.identity;
		ball.transform.localRotation = Quaternion.identity;
	}

	private void FirstServe()
	{
		float playerX = field.InverseTransformPoint(camTrans.position).x;
		Vector3 ballPos = new Vector3(playerX, (floorY + ceilingY) * 0.5f, Paddle.Thickness + ball.Radius);

		serveTimer = 1.5f;
		ball.transform.localPosition = ballPos;
		ball.Velocity = new Vector3(0f, Random.Range(-0.4f, 0.4f), 1f).normalized * currBallSpeed;
		AIPaddle.transform.localPosition = new Vector3(ballPos.x, ballPos.y, Paddle.Thickness * 0.5f);
	}

	private void Update()
	{
		if (!game.Running) return;

		float deltaTime = Time.deltaTime;
		Vector3 cameraPos = field.InverseTransformPoint(camTrans.position);

		// check player is within range, pauses otherwise
		bool tooClose = cameraPos.z < allowedCamDist.x;
		bool inRange = !tooClose && cameraPos.z <= allowedCamDist.y;
		if (!inRange != game.Paused) game.PauseGame(!inRange, null, tooClose ? "too close to wall!" : "too far from wall!");

		if (game.Paused) return;

		float hitPlaneZ = cameraPos.z - hitOffset;

		Vector3 ballPos = ball.transform.localPosition;
		ballPos.x = Mathf.MoveTowards(ballPos.x, cameraPos.x, followSpeed * deltaTime);

		float playerY = Mathf.Clamp(cameraPos.y, floorY + Paddle.HalfHeight, ceilingY - Paddle.HalfHeight);
		MovePaddles(ballPos, playerY, hitPlaneZ, deltaTime);

		if (serveTimer > 0f)
		{
			serveTimer -= deltaTime;
			ball.transform.localPosition = ballPos;
			return;
		}

		Vector3 ballVelocity = ball.Velocity;
		ballPos += ballVelocity * deltaTime;

		BounceVertical(ref ballPos, ref ballVelocity);
		BounceAI(ref ballPos, ref ballVelocity);

		// try player hit
		bool reachedPlayer = ballVelocity.z > 0f && ballPos.z + ball.Radius >= hitPlaneZ;
		if (reachedPlayer && !TryReturnBall(ref ballPos, ref ballVelocity, playerY))
		{
			Stop();
			return;
		}

		ball.transform.localPosition = ballPos;
		ball.Velocity = ballVelocity;
	}

	private void MovePaddles(Vector3 ballPos, float playerY, float hitPlaneZ, float deltaTime)
	{
		// the AI paddle chases the ball's height, speed-limited
		float AITargetY = Mathf.Clamp(ballPos.y + AIAimOffset, floorY + Paddle.HalfHeight, ceilingY - Paddle.HalfHeight);
		float AIY = Mathf.MoveTowards(AIPaddle.transform.localPosition.y, AITargetY, AISpeed * deltaTime);

		plrPaddle.transform.localPosition = new Vector3(ballPos.x, playerY, hitPlaneZ + Paddle.Thickness * 0.5f);
		AIPaddle.transform.localPosition = new Vector3(ballPos.x, AIY, Paddle.Thickness * 0.5f);
	}

	private void BounceVertical(ref Vector3 ballPos, ref Vector3 ballVelocity)
	{
		float radius = ball.Radius;
		if (ballPos.y + radius > ceilingY)
		{
			audioSource.PlayOneShot(bounceClip);
			ballPos.y = ceilingY - radius;
			ballVelocity.y = -Mathf.Abs(ballVelocity.y);
		}
		else if (ballPos.y - radius < floorY)
		{
			audioSource.PlayOneShot(bounceClip);
			ballPos.y = floorY + radius;
			ballVelocity.y = Mathf.Abs(ballVelocity.y);
		}
	}

	// AI side. If the AI paddle is there it returns the ball by segment, same as the player; if it missed, the wall still returns it
	private void BounceAI(ref Vector3 ballPos, ref Vector3 ballVelocity)
	{
		float radius = ball.Radius;
		if (ballVelocity.z >= 0f || ballPos.z - radius >= Paddle.Thickness) return;

		BallHit(false);	
		ballPos.z = Paddle.Thickness + radius;

		float hitOffset = ballPos.y - AIPaddle.transform.localPosition.y;
		if (Mathf.Abs(hitOffset) <= Paddle.HalfHeight + radius)
		{
			ballVelocity = SegmentReturn(hitOffset, 1f);
		}
		else
		{
			ballVelocity.z = Mathf.Abs(ballVelocity.z);
		}
	}

	// Called once the ball reaches the player's plane. Returns false if the player missed.
	private bool TryReturnBall(ref Vector3 ballPos, ref Vector3 ballVel, float playerY)
	{
		float hitOffset = ballPos.y - playerY; // how far off the paddle's centre the ball landed
		if (Mathf.Abs(hitOffset) > Paddle.HalfHeight + ball.Radius) return false;

		BallHit(true);
		RollAIAimOffset();		

		// like the arcade, speed and return angles step up at set volleys
		if (System.Array.IndexOf(speedUpHits, game.Hits) >= 0)
		{
			currBallSpeed *= speedUpFactor;
			angleScale *= angleBoost;
		}
		currBallSpeed = Mathf.Min(currBallSpeed + hitSpeedUp, 6);

		// no position snap: the ball turns around where it is, so it never jumps (and never ends up nearer the camera than it was)
		ballVel = SegmentReturn(hitOffset, -1f);
		return true;
	}

	// Without an offset the AI tracks the ball exactly, so a centre hit gives an endless straight volley.
	// Rolled once per volley: re-rolling every frame makes the target jump around and the paddle stutters.
	private void RollAIAimOffset()
	{
		AIAimOffset = Random.Range(-1f, 1f) * AIAimError * Paddle.HalfHeight;
	}

	private void BallHit(bool plrHit)
	{
		audioSource.PlayOneShot(hitClip);
		game.BallHit(plrHit);
	}

	// Arcade-style return: the paddle segment that was hit fixes the outgoing angle, whatever the incoming angle was.
	// zDirection: -1 sends the ball towards the wall (player's return), +1 towards the player (AI's return).
	private Vector3 SegmentReturn(float hitOffset, float zDirection)
	{
		int segmentCount = segmentAngles.Length;
		float height01 = Mathf.InverseLerp(-Paddle.HalfHeight, Paddle.HalfHeight, hitOffset); // 0 = bottom edge, 1 = top edge
		int segment = Mathf.Clamp(Mathf.FloorToInt(height01 * segmentCount), 0, segmentCount - 1);
		float angle = Mathf.Clamp(segmentAngles[segment] * angleScale, -75f, 75f) * Mathf.Deg2Rad;
		
		return new Vector3(0f, Mathf.Sin(angle), zDirection * Mathf.Cos(angle)) * currBallSpeed;
	}
}

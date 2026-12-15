// Claude

using UnityEngine;

// The play space, in the tracked image's frame: origin = image centre,
// x = right, y = up (world up), z = out of the wall towards the player.
// The wall is the plane z = 0; the player's hit plane is hitDistance in front of the camera.
public class PongField : MonoBehaviour
{
	[SerializeField] private Paddle paddlePrefab;
	[SerializeField] private PongBall ballPrefab;

	[Header("Field (metres)")]
	[SerializeField] private float halfHeight = 0.8f;      // ceiling/floor at +-halfHeight
	[SerializeField] private float AIPaddleZ = 0.05f;      // front face of the AI paddle (the wall)

	[Header("Player")]
	[SerializeField] private float hitDistance = 1f;       // ball is returned this far in front of the camera
	[SerializeField] private Vector2 distanceRange = new(1.2f, 4f); // allowed camera distance from the wall
	[SerializeField] private bool showPlrPaddle = false; // doc uses a ring UI instead

	[Header("Ball")]
	[SerializeField] private float startSpeed = 1.5f;
	[SerializeField] private float speedUpPerHit = 1.05f;
	[SerializeField] private float maxSpeed = 6f;
	[SerializeField] private float spin = 0.8f;            // how much hitting off-centre bends the return
	[SerializeField] private float serveDelay = 1.5f;
	[SerializeField] private float AISpeed = 1.2f;
	[SerializeField] private float followSpeed = 2f;       // ball/paddles drift sideways to follow the player

	private Game game;
	private Transform camTrans;
	private Paddle plrPaddle, AIPaddle;
	private PongBall ball;
	private float serveTimer;

	private void Awake()
	{
		game = GetComponent<Game>();
	}

	public void Begin(Transform image, Camera camera)
	{
		camTrans = camera.transform;

		PlaceOnWall(image);
		SpawnObjects();
		Serve();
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

		transform.SetPositionAndRotation(image.position, Quaternion.LookRotation(normal, up.normalized));
	}

	private void SpawnObjects()
	{
		plrPaddle = Instantiate(paddlePrefab, transform);
		AIPaddle = Instantiate(paddlePrefab, transform);
		ball = Instantiate(ballPrefab, transform);

		plrPaddle.transform.localRotation = Quaternion.identity;
		AIPaddle.transform.localRotation = Quaternion.identity;
		ball.transform.localRotation = Quaternion.identity;

		plrPaddle.SetVisible(showPlrPaddle);
	}

	private void Serve()
	{
		float playerX = transform.InverseTransformPoint(camTrans.position).x;

		ball.transform.localPosition = new Vector3(playerX, 0f, AIPaddleZ + ball.Radius + 0.1f);
		ball.Velocity = new Vector3(0f, Random.Range(-0.4f, 0.4f), 1f).normalized * startSpeed;
		serveTimer = serveDelay;
	}

	private void Update()
	{
		if (!game.Running | game.Paused) return;

		float deltaTime = Time.deltaTime;
		Vector3 cameraPos = transform.InverseTransformPoint(camTrans.position); // camera in field space

		// too near/far: hide the ball and hold everything until the player steps back into range
		bool inRange = cameraPos.z >= distanceRange.x && cameraPos.z <= distanceRange.y;
		ball.gameObject.SetActive(inRange);
		if (!inRange) return;

		Vector3 ballPos = ball.transform.localPosition;
		ballPos.x = Mathf.MoveTowards(ballPos.x, cameraPos.x, followSpeed * deltaTime);

		float hitPlaneZ = cameraPos.z - hitDistance;
		float playerY = Mathf.Clamp(cameraPos.y, -halfHeight + plrPaddle.HalfHeight, halfHeight - plrPaddle.HalfHeight);
		MovePaddles(ballPos, playerY, hitPlaneZ, deltaTime);

		if (serveTimer > 0f)
		{
			serveTimer -= deltaTime;
			ball.transform.localPosition = ballPos;
			return;
		}

		Vector3 ballVelocity = ball.Velocity;
		ballPos += ballVelocity * deltaTime;

		BounceOffCeilingAndFloor(ref ballPos, ref ballVelocity);
		BounceOffWall(ref ballPos, ref ballVelocity);

		bool reachedPlayer = ballVelocity.z > 0f && ballPos.z + ball.Radius >= hitPlaneZ;
		if (reachedPlayer && !TryReturnBall(ref ballPos, ref ballVelocity, playerY, hitPlaneZ))
		{
			Lose();
			return;
		}

		ball.transform.localPosition = ballPos;
		ball.Velocity = ballVelocity;
	}

	private void MovePaddles(Vector3 ballPos, float playerY, float hitPlaneZ, float deltaTime)
	{
		// the AI paddle chases the ball's height, speed-limited
		float AIReach = halfHeight - AIPaddle.HalfHeight;
		float AITargetY = Mathf.Clamp(ballPos.y, -AIReach, AIReach);
		float AIY = Mathf.MoveTowards(AIPaddle.transform.localPosition.y, AITargetY, AISpeed * deltaTime);

		plrPaddle.transform.localPosition = new Vector3(ballPos.x, playerY, hitPlaneZ + plrPaddle.Thickness * 0.5f);
		AIPaddle.transform.localPosition = new Vector3(ballPos.x, AIY, AIPaddleZ - AIPaddle.Thickness * 0.5f);
	}

	private void BounceOffCeilingAndFloor(ref Vector3 ballPos, ref Vector3 ballVelocity)
	{
		float radius = ball.Radius;
		if (ballPos.y + radius > halfHeight)
		{
			ballPos.y = halfHeight - radius;
			ballVelocity.y = -Mathf.Abs(ballVelocity.y);
		}
		else if (ballPos.y - radius < -halfHeight)
		{
			ballPos.y = -halfHeight + radius;
			ballVelocity.y = Mathf.Abs(ballVelocity.y);
		}
	}

	// AI side: the wall always returns the ball, the AI paddle just follows for show
	// TODO: do lerp instead of velocity
	private void BounceOffWall(ref Vector3 ballPos, ref Vector3 ballVelocity)
	{
		float radius = ball.Radius;
		if (ballVelocity.z < 0f && ballPos.z - radius < AIPaddleZ)
		{
			ballPos.z = AIPaddleZ + radius;
			ballVelocity.z = Mathf.Abs(ballVelocity.z);
		}
	}

	// Called once the ball reaches the player's plane. Returns false if the player missed.
	private bool TryReturnBall(ref Vector3 ballPos, ref Vector3 ballVelocity, float playerY, float hitPlaneZ)
	{
		float hitOffset = ballPos.y - playerY; // how far off the paddle's centre the ball landed
		if (Mathf.Abs(hitOffset) > plrPaddle.HalfHeight + ball.Radius) return false;

		float newSpeed = Mathf.Min(ballVelocity.magnitude * speedUpPerHit, maxSpeed);
		ballVelocity.z = -Mathf.Abs(ballVelocity.z);
		ballVelocity.y += hitOffset / plrPaddle.HalfHeight * spin;
		ballVelocity = ballVelocity.normalized * newSpeed;
		ballPos.z = hitPlaneZ - ball.Radius;

		game.AddHit();
		return true;
	}

	private void Lose()
	{
		game.GameResult(false);
	}
}

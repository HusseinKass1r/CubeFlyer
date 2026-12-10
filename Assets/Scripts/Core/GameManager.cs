using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CubeFlyer
{
    public enum GameState { Menu, Ready, Playing, Paused, GameOver }

    /// <summary>
    /// Runs the game loop: states, spawning walls and enemies, scoring and collisions.
    /// Everything in the scene is built from code when this component wakes up.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Speed")]
        public float baseScrollSpeed = 4f;
        public float speedPerPoint = 0.08f;
        public float maxExtraSpeed = 2.5f;
        public float menuScrollSpeed = 2f;

        [Header("Walls (green)")]
        public float wallSpacing = 6.5f;
        public float wallWidth = 1.2f;
        public float startGap = 3.6f;
        public float minGap = 2.5f;
        public float gapShrinkPerPoint = 0.04f;

        [Header("Enemies (red)")]
        public float enemyStartChance = 0.35f;
        public float enemyChancePerPoint = 0.04f;
        public float enemyMaxChance = 0.85f;

        public GameState State { get; private set; } = GameState.Menu;
        public int Score { get; private set; }
        public int BestScore { get; private set; }
        public float CurrentSpeed { get; private set; }

        public Camera Cam { get; private set; }
        public Bird Bird { get; private set; }
        public UIController UI { get; private set; }
        public AudioManager Audio { get; private set; }
        public Visuals Visuals { get; private set; }
        public CameraShake Shake { get; private set; }

        public float HalfHeight => Cam.orthographicSize;
        public float HalfWidth => Cam.orthographicSize * Cam.aspect;
        float SpawnX => HalfWidth + 2f;

        const string BestKey = "BestScore";

        readonly List<WallPair> walls = new List<WallPair>();
        readonly List<Enemy> enemies = new List<Enemy>();
        Transform worldRoot;
        float distanceSinceWall;
        bool enemySpawnedThisGap;
        float lastGapCenter;
        bool newBest;
        GameState stateBeforePause;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureExists()
        {
            if (FindAnyObjectByType<GameManager>() == null)
                new GameObject("Game").AddComponent<GameManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Application.targetFrameRate = 120;
            Time.timeScale = 1f;
            BestScore = PlayerPrefs.GetInt(BestKey, 0);

            SetupCamera();
            worldRoot = new GameObject("World").transform;

            Visuals = gameObject.AddComponent<Visuals>();
            Visuals.Build(Cam);
            Audio = gameObject.AddComponent<AudioManager>();
            Bird = Bird.Create();
            UI = gameObject.AddComponent<UIController>();
            UI.Build();
        }

        void Start()
        {
            GoToMenu();
        }

        void SetupCamera()
        {
            Cam = Camera.main;
            if (Cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                Cam = go.AddComponent<Camera>();
            }
            if (Cam.GetComponent<AudioListener>() == null) Cam.gameObject.AddComponent<AudioListener>();
            Cam.orthographic = true;
            Cam.orthographicSize = 5f;
            Cam.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.04f, 0.03f, 0.09f);
            Shake = Cam.gameObject.AddComponent<CameraShake>();
        }

        void Update()
        {
            if (GameInput.PausePressed())
            {
                if (State == GameState.Playing || State == GameState.Ready) Pause();
                else if (State == GameState.Paused) Resume();
            }

            switch (State)
            {
                case GameState.Menu:
                    CurrentSpeed = menuScrollSpeed;
                    Bird.IdleBob(Time.deltaTime);
                    if (GameInput.FlapPressed()) StartGame();
                    break;

                case GameState.Ready:
                    CurrentSpeed = baseScrollSpeed;
                    Bird.IdleBob(Time.deltaTime);
                    if (GameInput.FlapPressed())
                    {
                        State = GameState.Playing;
                        UI.HideReady();
                        Bird.Flap();
                    }
                    break;

                case GameState.Playing:
                    CurrentSpeed = baseScrollSpeed + Mathf.Min(maxExtraSpeed, Score * speedPerPoint);
                    if (GameInput.FlapPressed()) Bird.Flap();
                    Bird.Tick(Time.deltaTime, HalfHeight);
                    MoveWorld(Time.deltaTime);
                    SpawnLogic(Time.deltaTime);
                    CheckScore();
                    CheckCollisions();
                    break;

                case GameState.GameOver:
                    CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, 0f, Time.deltaTime * 6f);
                    MoveWorld(Time.deltaTime);
                    if (UI.GameOverReady && GameInput.FlapPressed()) StartGame();
                    break;
            }
        }

        // ---------------------------------------------------------------- world

        void MoveWorld(float dt)
        {
            float dx = CurrentSpeed * dt;
            float killX = -HalfWidth - 3f;

            for (int i = walls.Count - 1; i >= 0; i--)
            {
                var w = walls[i];
                w.transform.position += Vector3.left * dx;
                if (w.transform.position.x < killX) { walls.RemoveAt(i); Destroy(w.gameObject); }
            }

            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                e.transform.position += Vector3.left * dx;
                e.Tick(dt);
                if (e.transform.position.x < killX) { enemies.RemoveAt(i); Destroy(e.gameObject); }
            }
        }

        void SpawnLogic(float dt)
        {
            distanceSinceWall += CurrentSpeed * dt;

            if (!enemySpawnedThisGap && distanceSinceWall >= wallSpacing * 0.5f)
            {
                enemySpawnedThisGap = true;
                TrySpawnEnemy();
            }

            if (distanceSinceWall >= wallSpacing)
            {
                distanceSinceWall -= wallSpacing;
                SpawnWall();
                enemySpawnedThisGap = false;
            }
        }

        void SpawnWall()
        {
            float gap = Mathf.Max(minGap, startGap - Score * gapShrinkPerPoint);
            float limit = HalfHeight - gap * 0.5f - 0.7f;
            float center = Mathf.Clamp(lastGapCenter + Random.Range(-2.8f, 2.8f), -limit, limit);
            lastGapCenter = center;
            walls.Add(WallPair.Create(worldRoot, SpawnX, center, gap, wallWidth, HalfHeight));
        }

        void TrySpawnEnemy()
        {
            if (walls.Count == 0) return;
            float chance = Mathf.Min(enemyMaxChance, enemyStartChance + Score * enemyChancePerPoint);
            if (Random.value > chance) return;

            float amp = Random.Range(0.6f, 1.6f);
            float range = HalfHeight - amp - 0.9f;
            float y = Random.Range(-range, range);
            enemies.Add(Enemy.Create(worldRoot, new Vector3(SpawnX, y, 0f), amp, Random.Range(1.6f, 3.2f)));
        }

        void ClearWorld()
        {
            foreach (var w in walls) if (w) Destroy(w.gameObject);
            foreach (var e in enemies) if (e) Destroy(e.gameObject);
            walls.Clear();
            enemies.Clear();
        }

        // ------------------------------------------------------- score / death

        void CheckScore()
        {
            float birdX = Bird.transform.position.x;
            foreach (var w in walls)
            {
                if (w.Scored || w.transform.position.x + wallWidth * 0.5f >= birdX) continue;
                w.Scored = true;
                Score++;
                UI.SetScore(Score);
                Audio.Play(Audio.score, 0.8f, 0f);
                Bird.ScoreSparkle();
                Visuals.ScorePulse();
            }
        }

        void CheckCollisions()
        {
            Rect r = Bird.HitRect;
            foreach (var w in walls) if (w.Overlaps(r)) { Die(); return; }
            foreach (var e in enemies) if (e.Overlaps(r)) { Die(); return; }
            if (Bird.transform.position.y < -HalfHeight) Die();
        }

        void Die()
        {
            State = GameState.GameOver;
            newBest = Score > BestScore;
            if (newBest)
            {
                BestScore = Score;
                PlayerPrefs.SetInt(BestKey, BestScore);
                PlayerPrefs.Save();
            }

            Bird.Explode();
            Shake.AddTrauma(1f);
            Visuals.DeathFlash();
            Audio.Play(Audio.death, 1f, 0f);
            Audio.SetMuffled(true);
            StartCoroutine(DeathSequence());
        }

        IEnumerator DeathSequence()
        {
            // short hit-stop so the impact reads
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(0.12f);
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(0.8f);
            UI.ShowGameOver(Score, BestScore, newBest);
        }

        // ------------------------------------------------------ state changes

        public void StartGame()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            ClearWorld();
            Score = 0;
            distanceSinceWall = wallSpacing - 1f;
            enemySpawnedThisGap = true;
            lastGapCenter = 0f;
            Bird.ResetBird();
            State = GameState.Ready;
            UI.ShowGameHud();
            Audio.Play(Audio.start, 0.7f, 0f);
            Audio.SetMuffled(false);
        }

        public void GoToMenu()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            ClearWorld();
            Bird.ResetBird();
            State = GameState.Menu;
            UI.ShowMenu(BestScore);
            Audio.SetMuffled(false);
        }

        public void Pause()
        {
            if (State != GameState.Playing && State != GameState.Ready) return;
            stateBeforePause = State;
            State = GameState.Paused;
            Time.timeScale = 0f;
            UI.ShowPause(true);
            Audio.SetMuffled(true);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            State = stateBeforePause;
            Time.timeScale = 1f;
            UI.ShowPause(false);
            Audio.SetMuffled(false);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

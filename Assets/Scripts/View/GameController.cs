using System.Collections;
using System.Collections.Generic;
using ChessMaster.Core;
using ChessMaster.UI;
using UnityEngine;

namespace ChessMaster.View
{
    /// <summary>Pengatur permainan: memilih bidak (Raycast), menjalankan langkah, animasi, dan suara.</summary>
    public sealed class GameController : MonoBehaviour
    {
        public ChessGame Game { get; private set; }
        public CameraController View { get; private set; }
        public AudioManager Audio { get; private set; }
        public bool InMenu { get; private set; }
        public bool Busy { get; private set; }
        public bool AutoRotate = true;
        public string WhiteName = "Pemain Putih";
        public string BlackName = "Pemain Hitam";
        /// <summary>True bila pemain harus memilih bidak promosi.</summary>
        public bool AwaitingPromotion { get { return promotionTo >= 0; } }

        private readonly GameObject[] pieces = new GameObject[64];
        private BoardView board;
        private PieceFactory factory;
        private Transform pieceRoot;
        private List<Move> moves = new List<Move>();
        private int selected = -1;
        private int promotionFrom = -1, promotionTo = -1;
        private bool hasLastMove;
        private Move lastMove;
        private int whiteLost, blackLost;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            new GameObject("Chess Master 3D").AddComponent<GameController>();
        }

        private void Awake()
        {
            SetupScene();
            board = new BoardView(transform);
            factory = new PieceFactory();
            pieceRoot = new GameObject("Pieces").transform;
            pieceRoot.SetParent(transform, false);
            Audio = gameObject.AddComponent<AudioManager>();
            gameObject.AddComponent<GameUI>().Init(this);
            ShowMenu();
        }

        private void SetupScene()
        {
            // Matikan lampu bawaan scene agar pencahayaan selalu sama.
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var old in root.GetComponentsInChildren<Light>()) old.enabled = false;

            Camera cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            View = gameObject.AddComponent<CameraController>();
            View.Init(cam);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.35f, 0.40f);
            AddLight("Key Light", new Vector3(52, -35, 0), new Color(1f, 0.95f, 0.86f), 0.95f, LightShadows.Soft);
            AddLight("Fill Light", new Vector3(30, 140, 0), new Color(0.6f, 0.72f, 1f), 0.45f, LightShadows.None);
            QualitySettings.shadowDistance = 60f;
            QualitySettings.antiAliasing = 4;
        }

        private void AddLight(string name, Vector3 angles, Color color, float intensity, LightShadows shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(angles);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = shadows;
        }

        // ---------------- Alur permainan ----------------

        public void ShowMenu()
        {
            ResetMatch();
            InMenu = true;
            View.Spin = true;
            View.ResetZoom();
        }

        /// <summary>Dipakai oleh tombol Mulai dan Restart.</summary>
        public void StartMatch()
        {
            ResetMatch();
            InMenu = false;
            View.Spin = false;
            View.ResetZoom();
            View.FaceWhite();
        }

        private void ResetMatch()
        {
            StopAllCoroutines();
            Busy = false;
            Game = new ChessGame();
            hasLastMove = false;
            whiteLost = blackLost = 0;
            CancelPromotion();
            // Termasuk bidak tertangkap, walaupun animasinya belum selesai.
            foreach (Transform child in pieceRoot) Destroy(child.gameObject);

            for (int s = 0; s < 64; s++)
            {
                pieces[s] = null;
                if (!Game.Position[s].IsEmpty) Spawn(Game.Position[s], s);
            }
            Select(-1);
        }

        private void Spawn(Piece piece, int square)
        {
            var go = factory.Create(piece, pieceRoot);
            go.transform.localPosition = BoardView.WorldPosition(square);
            go.AddComponent<SquareRef>().Square = square;
            pieces[square] = go;
        }

        public void ClaimDraw()
        {
            if (Busy) return;
            Game.ClaimDraw();
            Select(-1);
        }

        // ---------------- Input mouse ----------------

        private int SquareAt(Vector2 screenPoint)
        {
            RaycastHit hit;
            if (!Physics.Raycast(View.Camera.ScreenPointToRay(screenPoint), out hit, 200f)) return -1;
            var reference = hit.collider.GetComponent<SquareRef>();
            return reference != null ? reference.Square : -1;
        }

        private bool CanPlay { get { return !InMenu && !Busy && !AwaitingPromotion && !Game.IsOver; } }

        public void Hover(Vector2 screenPoint, bool overUi)
        {
            board.SetHover(CanPlay && !overUi ? SquareAt(screenPoint) : -1);
        }

        public void Click(Vector2 screenPoint)
        {
            if (!CanPlay) return;
            int square = SquareAt(screenPoint);
            if (square < 0) { Select(-1); return; }

            if (selected >= 0)
            {
                foreach (var m in moves)
                {
                    if (m.To != square) continue;
                    if (m.Promotion != PieceType.None)
                    {
                        promotionFrom = selected;
                        promotionTo = square;
                        board.SetHover(-1);
                    }
                    else Play(selected, square, PieceType.Queen);
                    return;
                }
            }

            Piece piece = Game.Position[square];
            if (!piece.IsEmpty && piece.Color == Game.SideToMove && square != selected)
            {
                Select(square);
                Audio.PlaySelect();
            }
            else Select(-1);
        }

        public void ChoosePromotion(PieceType type)
        {
            int from = promotionFrom, to = promotionTo;
            CancelPromotion();
            Play(from, to, type);
        }

        public void CancelPromotion()
        {
            promotionFrom = promotionTo = -1;
        }

        private void Select(int square)
        {
            if (selected >= 0 && pieces[selected] != null)
                pieces[selected].transform.localPosition = BoardView.WorldPosition(selected);
            selected = square;
            moves = square >= 0 ? Game.LegalMovesFrom(square) : new List<Move>();
            if (square >= 0 && pieces[square] != null)
                pieces[square].transform.localPosition = BoardView.WorldPosition(square) + Vector3.up * 0.18f;
            board.Refresh(Game, selected, moves, hasLastMove, lastMove);
        }

        // ---------------- Menjalankan langkah ----------------

        private void Play(int from, int to, PieceType promotion)
        {
            Move move;
            if (!Game.TryMove(from, to, out move, promotion)) return;
            Select(-1);
            board.SetHover(-1);
            StartCoroutine(Animate(move));
        }

        private IEnumerator Animate(Move move)
        {
            Busy = true;
            GameObject mover = pieces[move.From];
            int victimSquare = move.Kind == MoveKind.EnPassant
                ? Squares.Index(Squares.File(move.To), Squares.Rank(move.From))
                : move.To;
            GameObject victim = pieces[victimSquare];

            pieces[victimSquare] = null;
            pieces[move.From] = null;
            pieces[move.To] = mover;
            mover.GetComponent<SquareRef>().Square = move.To;

            GameObject rook = null;
            int rookFrom = 0, rookTo = 0;
            if (move.Kind == MoveKind.CastleKingSide || move.Kind == MoveKind.CastleQueenSide)
            {
                int home = Squares.Rank(move.From) * 8;
                bool kingSide = move.Kind == MoveKind.CastleKingSide;
                rookFrom = home + (kingSide ? 7 : 0);
                rookTo = home + (kingSide ? 5 : 3);
                rook = pieces[rookFrom];
                pieces[rookFrom] = null;
                pieces[rookTo] = rook;
                rook.GetComponent<SquareRef>().Square = rookTo;
            }

            Vector3 start = mover.transform.localPosition;
            Vector3 end = BoardView.WorldPosition(move.To);
            float lift = Game.Position[move.To].Type == PieceType.Knight ? 1.6f : 0.4f;
            const float duration = 0.38f;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                float t = Mathf.SmoothStep(0f, 1f, time / duration);
                mover.transform.localPosition = Vector3.Lerp(start, end, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * lift);
                if (rook != null)
                    rook.transform.localPosition = Vector3.Lerp(BoardView.WorldPosition(rookFrom), BoardView.WorldPosition(rookTo), t)
                                                   + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 1.2f);
                yield return null;
            }
            mover.transform.localPosition = end;
            if (rook != null) rook.transform.localPosition = BoardView.WorldPosition(rookTo);

            if (victim != null) { MoveToTray(victim); Audio.PlayCapture(); }
            else Audio.PlayMove();

            if (move.Promotion != PieceType.None)
            {
                Destroy(mover);
                Spawn(Game.Position[move.To], move.To);
            }

            hasLastMove = true;
            lastMove = move;
            Select(-1);

            yield return new WaitForSeconds(0.2f);
            if (Game.Status == GameStatus.Checkmate) Audio.PlayWin();
            else if (Game.Status == GameStatus.Check) Audio.PlayCheck();

            if (AutoRotate && !Game.IsOver)
            {
                if (Game.SideToMove == PieceColor.White) View.FaceWhite(); else View.FaceBlack();
                yield return new WaitForSeconds(0.35f);
            }
            Busy = false;
        }

        /// <summary>Bidak yang tertangkap diletakkan di samping papan.</summary>
        private void MoveToTray(GameObject victim)
        {
            bool wasWhite = victim.name.StartsWith(PieceColor.White.ToString());
            int i = wasWhite ? whiteLost++ : blackLost++;
            Destroy(victim.GetComponent<Collider>());
            float side = wasWhite ? -1f : 1f;
            victim.transform.localScale = Vector3.one * 0.62f;
            victim.transform.localPosition = new Vector3(side * (4.95f + (i / 8) * 0.55f), -0.4f, side * (-3.4f + (i % 8) * 0.9f));
        }
    }
}

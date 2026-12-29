using System;
using ChessMaster.Core;
using ChessMaster.View;
using UnityEngine;

namespace ChessMaster.UI
{
    /// <summary>Menu utama, informasi giliran, tombol, dan dialog (IMGUI, tanpa paket tambahan).</summary>
    public sealed class GameUI : MonoBehaviour
    {
        private static readonly Color Gold = new Color(0.94f, 0.76f, 0.38f);

        private GameController game;
        private Texture2D panelTex, goldTex, whiteTex, blackTex;
        private GUIStyle title, heading, body, small, button, primary, field, coordinate;
        private bool showHelp;
        private string confirmText;
        private Action confirmAction;
        private bool resultHidden;
        private float width, height, scale;

        public void Init(GameController controller)
        {
            game = controller;
        }

        // ---------------- Gaya ----------------

        private static Texture2D Fill(Color color)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, color);
            t.Apply();
            t.hideFlags = HideFlags.HideAndDontSave;
            return t;
        }

        private static GUIStyle Text(int size, Color color, FontStyle font = FontStyle.Normal)
        {
            var s = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = font,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            s.normal.textColor = s.hover.textColor = color;
            return s;
        }

        private static GUIStyle Button(Texture2D normal, Texture2D hover, Color text, Color hoverText)
        {
            var s = new GUIStyle(GUI.skin.button) { fontSize = 18, fontStyle = FontStyle.Bold };
            s.normal.background = normal;
            s.hover.background = s.active.background = s.focused.background = hover;
            s.normal.textColor = s.focused.textColor = text;
            s.hover.textColor = s.active.textColor = hoverText;
            return s;
        }

        private void BuildStyles()
        {
            panelTex = Fill(new Color(0.04f, 0.05f, 0.08f, 0.90f));
            goldTex = Fill(Gold);
            whiteTex = Fill(new Color(0.95f, 0.94f, 0.90f));
            blackTex = Fill(new Color(0.02f, 0.02f, 0.03f));
            var idle = Fill(new Color(0.17f, 0.19f, 0.25f, 0.96f));
            var bright = Fill(new Color(1f, 0.85f, 0.52f));
            var ink = new Color(0.08f, 0.07f, 0.05f);

            title = Text(58, Gold, FontStyle.Bold);
            heading = Text(28, Color.white, FontStyle.Bold);
            body = Text(18, new Color(0.90f, 0.91f, 0.94f));
            small = Text(14, new Color(0.65f, 0.68f, 0.76f));
            coordinate = Text(15, Gold, FontStyle.Bold);
            button = Button(idle, goldTex, Color.white, ink);
            primary = Button(goldTex, bright, ink, ink);
            field = new GUIStyle(GUI.skin.textField) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
        }

        private void Panel(Rect r)
        {
            GUI.DrawTexture(r, panelTex);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2), goldTex);
        }

        // ---------------- Gambar ----------------

        private void OnGUI()
        {
            if (game == null) return;
            if (title == null || panelTex == null) BuildStyles();

            Event e = Event.current;
            Vector2 mouse = e.mousePosition; // piksel layar, sebelum diskalakan
            Vector2 screenPoint = new Vector2(mouse.x, Screen.height - mouse.y);

            scale = Mathf.Max(0.4f, Mathf.Min(Screen.width / 1100f, Screen.height / 720f));
            width = Screen.width / scale;
            height = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            bool overUi = !game.InMenu && (mouse.y / scale < 84 || mouse.y / scale > height - 72);
            bool modal = confirmAction != null || showHelp || game.AwaitingPromotion;

            if (game.InMenu) DrawMenu(modal);
            else DrawHud(modal);

            if (showHelp) DrawHelp();
            else if (confirmAction != null) DrawConfirm();
            else if (game.AwaitingPromotion) DrawPromotion();

            bool resultOpen = !game.InMenu && !modal && game.Game.IsOver && !game.Busy && !resultHidden;
            if (resultOpen) DrawResult();
            modal = confirmAction != null || showHelp || game.AwaitingPromotion || resultOpen;

            // Tombol UI yang diklik sudah mengubah event menjadi "Used", jadi tidak tembus ke papan.
            if (e.type == EventType.MouseDown && e.button == 0 && !overUi && !modal) { game.Click(screenPoint); e.Use(); }
            else if (e.type == EventType.MouseDrag && e.button == 1 && !game.InMenu) { game.View.Orbit(e.delta); e.Use(); }
            else if (e.type == EventType.ScrollWheel && !game.InMenu) { game.View.Zoom(e.delta.y); e.Use(); }
            else if (e.type == EventType.Repaint) game.Hover(screenPoint, overUi || modal || game.InMenu);
        }

        private void DrawMenu(bool modal)
        {
            float x = width / 2 - 230, y = height / 2 - 310;
            GUI.enabled = !modal;
            Panel(new Rect(x, y, 460, 620));

            GUI.Label(new Rect(x, y + 22, 460, 70), "CHESS MASTER", title);
            GUI.Label(new Rect(x, y + 82, 460, 70), "3D", title);
            GUI.Label(new Rect(x, y + 148, 460, 28), "Permainan catur dua pemain", small);

            GUI.Label(new Rect(x + 60, y + 190, 340, 26), "Nama pemain PUTIH", body);
            game.WhiteName = GUI.TextField(new Rect(x + 60, y + 218, 340, 36), game.WhiteName, 16, field);
            GUI.Label(new Rect(x + 60, y + 262, 340, 26), "Nama pemain HITAM", body);
            game.BlackName = GUI.TextField(new Rect(x + 60, y + 290, 340, 36), game.BlackName, 16, field);

            if (GUI.Button(new Rect(x + 60, y + 350, 340, 54), "NEW GAME", primary))
            {
                if (game.WhiteName.Trim().Length == 0) game.WhiteName = "Pemain Putih";
                if (game.BlackName.Trim().Length == 0) game.BlackName = "Pemain Hitam";
                resultHidden = false;
                GUIUtility.keyboardControl = 0;
                game.StartMatch();
            }
            if (GUI.Button(new Rect(x + 60, y + 414, 340, 44), "Cara Bermain", button)) showHelp = true;
            if (GUI.Button(new Rect(x + 60, y + 468, 340, 44), game.Audio.Muted ? "Suara: MATI" : "Suara: AKTIF", button))
                game.Audio.Muted = !game.Audio.Muted;
            if (GUI.Button(new Rect(x + 60, y + 522, 340, 44), "EXIT", button)) Quit();
            GUI.Label(new Rect(x, y + 580, 460, 26), "Dibuat dengan Unity dan C#", small);
            GUI.enabled = true;
        }

        private void DrawHud(bool modal)
        {
            ChessGame match = game.Game;
            if (!match.IsOver) resultHidden = false;
            if (Event.current.type == EventType.Repaint) DrawCoordinates();

            GUI.enabled = !modal;
            Panel(new Rect(0, 0, width, 80));

            DrawPlayer(new Rect(16, 14, 250, 52), game.WhiteName, PieceColor.White);
            DrawPlayer(new Rect(width - 266, 14, 250, 52), game.BlackName, PieceColor.Black);

            string turn = match.SideToMove == PieceColor.White ? "GILIRAN PUTIH" : "GILIRAN HITAM";
            string status = "Langkah ke-" + match.Position.FullmoveNumber;
            if (match.Status == GameStatus.Check) status = "SKAK! (CHECK) Selamatkan Raja";
            if (match.IsOver) { turn = "PERMAINAN SELESAI"; status = ResultText(); }
            GUI.Label(new Rect(width / 2 - 260, 8, 520, 40), turn, heading);
            GUI.Label(new Rect(width / 2 - 260, 46, 520, 28), status, body);

            Panel(new Rect(0, height - 68, width, 68));
            float y = height - 54;
            float x = width / 2 - 530;
            if (GUI.Button(new Rect(x, y, 130, 42), "New Game", primary))
                Ask("Akhiri partai ini dan kembali ke menu untuk permainan baru?", game.ShowMenu);
            if (GUI.Button(new Rect(x + 140, y, 120, 42), "Restart", button))
                Ask("Ulangi partai dari awal?", () => { resultHidden = false; game.StartMatch(); });
            if (GUI.Button(new Rect(x + 270, y, 100, 42), "Exit", button))
                Ask("Keluar dari permainan?", Quit);
            if (GUI.Button(new Rect(x + 390, y, 190, 42), game.AutoRotate ? "Putar Otomatis: ON" : "Putar Otomatis: OFF", button))
                game.AutoRotate = !game.AutoRotate;
            if (GUI.Button(new Rect(x + 590, y, 100, 42), "Putih", button)) game.View.FaceWhite();
            if (GUI.Button(new Rect(x + 700, y, 100, 42), "Hitam", button)) game.View.FaceBlack();
            if (GUI.Button(new Rect(x + 810, y, 90, 42), "Atas", button)) game.View.TopView();
            if (GUI.Button(new Rect(x + 910, y, 150, 42), game.Audio.Muted ? "Suara: MATI" : "Suara: AKTIF", button))
                game.Audio.Muted = !game.Audio.Muted;

            if (match.CanClaimDraw && !game.Busy && GUI.Button(new Rect(width / 2 - 90, height - 120, 180, 42), "Klaim Seri", primary))
                game.ClaimDraw();
            GUI.enabled = true;
        }

        private void DrawPlayer(Rect r, string playerName, PieceColor color)
        {
            bool active = !game.Game.IsOver && game.Game.SideToMove == color;
            if (active) GUI.DrawTexture(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), goldTex);
            GUI.DrawTexture(r, panelTex);
            GUI.DrawTexture(new Rect(r.x + 10, r.y + 10, 32, 32), goldTex);
            GUI.DrawTexture(new Rect(r.x + 12, r.y + 12, 28, 28), color == PieceColor.White ? whiteTex : blackTex);
            GUI.Label(new Rect(r.x + 48, r.y, r.width - 54, r.height), playerName, body);
        }

        /// <summary>Huruf a-h dan angka 1-8 di bingkai papan.</summary>
        private void DrawCoordinates()
        {
            for (int i = 0; i < 8; i++)
            {
                string file = ((char)('a' + i)).ToString();
                string rank = (i + 1).ToString();
                Coordinate(new Vector3(i - 3.5f, 0, -4.3f), file);
                Coordinate(new Vector3(i - 3.5f, 0, 4.3f), file);
                Coordinate(new Vector3(-4.3f, 0, i - 3.5f), rank);
                Coordinate(new Vector3(4.3f, 0, i - 3.5f), rank);
            }
        }

        private void Coordinate(Vector3 world, string text)
        {
            Vector3 p = game.View.Camera.WorldToScreenPoint(world);
            float x = p.x / scale, y = (Screen.height - p.y) / scale;
            if (p.z > 0 && y > 90 && y < height - 78) GUI.Label(new Rect(x - 14, y - 12, 28, 24), text, coordinate);
        }

        private string ResultText()
        {
            ChessGame match = game.Game;
            switch (match.Status)
            {
                case GameStatus.Checkmate:
                    bool white = match.Winner == PieceColor.White;
                    return "SKAKMAT! " + (white ? game.WhiteName + " (Putih)" : game.BlackName + " (Hitam)") + " menang";
                case GameStatus.Stalemate: return "Remis: Stalemate (tidak ada langkah sah)";
                case GameStatus.DrawInsufficientMaterial: return "Remis: bidak tidak cukup untuk skakmat";
                case GameStatus.DrawSeventyFiveMoves: return "Remis: aturan 75 langkah";
                case GameStatus.DrawFivefoldRepetition: return "Remis: posisi berulang 5 kali";
                case GameStatus.DrawClaimed: return "Remis: diklaim pemain";
                default: return "";
            }
        }

        // ---------------- Dialog ----------------

        private Rect Dialog(float w, float h)
        {
            var r = new Rect(width / 2 - w / 2, height / 2 - h / 2, w, h);
            Panel(r);
            return r;
        }

        private void Ask(string text, Action action)
        {
            confirmText = text;
            confirmAction = action;
        }

        private void DrawConfirm()
        {
            Rect r = Dialog(440, 180);
            GUI.Label(new Rect(r.x + 20, r.y + 20, 400, 70), confirmText, body);
            if (GUI.Button(new Rect(r.x + 50, r.y + 110, 150, 46), "Ya", primary))
            {
                Action action = confirmAction;
                confirmAction = null;
                action();
            }
            if (GUI.Button(new Rect(r.x + 240, r.y + 110, 150, 46), "Batal", button)) confirmAction = null;
        }

        private void DrawPromotion()
        {
            Rect r = Dialog(600, 160);
            GUI.Label(new Rect(r.x, r.y + 14, r.width, 40), "Promosi Pion: pilih bidak", heading);
            PieceType[] types = { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight };
            string[] names = { "Ratu", "Benteng", "Gajah", "Kuda" };
            for (int i = 0; i < 4; i++)
                if (GUI.Button(new Rect(r.x + 24 + i * 140, r.y + 70, 132, 56), names[i], button))
                    game.ChoosePromotion(types[i]);
        }

        private void DrawResult()
        {
            Rect r = Dialog(520, 240);
            GUI.Label(new Rect(r.x, r.y + 16, r.width, 40), "PERMAINAN SELESAI", heading);
            GUI.Label(new Rect(r.x + 20, r.y + 68, r.width - 40, 60), ResultText(), body);
            if (GUI.Button(new Rect(r.x + 24, r.y + 148, 148, 50), "Restart", primary)) game.StartMatch();
            if (GUI.Button(new Rect(r.x + 186, r.y + 148, 148, 50), "New Game", button)) game.ShowMenu();
            if (GUI.Button(new Rect(r.x + 348, r.y + 148, 148, 50), "Exit", button)) Quit();
            if (GUI.Button(new Rect(r.x + 186, r.y + 204, 148, 28), "Lihat papan", button)) resultHidden = true;
        }

        private void DrawHelp()
        {
            Rect r = Dialog(600, 440);
            GUI.Label(new Rect(r.x, r.y + 16, r.width, 40), "Cara Bermain", heading);
            GUI.Label(new Rect(r.x + 30, r.y + 64, r.width - 60, 300),
                "Klik kiri bidak sendiri, lalu klik petak tujuan.\n" +
                "Titik hijau = petak kosong yang bisa dituju.\n" +
                "Cincin jingga = bidak lawan yang bisa ditangkap.\n" +
                "Petak merah = Raja sedang di-skak.\n\n" +
                "Rokade: pilih Raja, lalu klik petak dua langkah ke arah Benteng.\n" +
                "En passant dan promosi pion sudah didukung.\n\n" +
                "Tahan klik kanan dan geser untuk memutar kamera.\n" +
                "Gunakan roda mouse untuk memperbesar atau memperkecil.\n\n" +
                "Pemenang ditentukan lewat Skakmat.", body);
            if (GUI.Button(new Rect(r.x + 220, r.y + 372, 160, 46), "Tutup", primary)) showHelp = false;
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

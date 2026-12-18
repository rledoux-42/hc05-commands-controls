// hc05-pilote.cs - Pilotage d'un robot (Arduino + HC-05) au clavier, comme dans un jeu.
//
// - Mode contrôle : chaque touche configurée envoie sa commande dès l'appui,
//   et (optionnellement) une autre commande au relâchement. Pas besoin d'Entrée.
// - Le tableau de droite permet de choisir quelle touche envoie quelle commande.
// - La configuration est enregistrée dans hc05_pilote.cfg, à côté de l'exe.
//
// Compilation : build.bat (utilise le compilateur C# fourni avec Windows).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Globalization;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("HC-05 Pilote")]
[assembly: System.Reflection.AssemblyProduct("HC-05 Pilote")]

namespace Hc05Pilote
{
    class Liaison
    {
        public Keys Touche = Keys.None;
        public string Appui = "";
        public string Relache = "";
    }

    static class NomsTouches
    {
        public static string Nom(Keys k)
        {
            switch (k)
            {
                case Keys.None: return "(aucune)";
                case Keys.Space: return "Espace";
                case Keys.Up: return "\u2191";
                case Keys.Down: return "\u2193";
                case Keys.Left: return "\u2190";
                case Keys.Right: return "\u2192";
                case Keys.ShiftKey: return "Maj";
                case Keys.ControlKey: return "Ctrl";
                case Keys.Menu: return "Alt";
                case Keys.Return: return "Entrée";
                case Keys.Back: return "Retour";
                case Keys.Tab: return "Tab";
                case Keys.Capital: return "Verr.Maj";
            }
            if (k >= Keys.D0 && k <= Keys.D9) return ((int)(k - Keys.D0)).ToString();
            if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return "Pavé " + (int)(k - Keys.NumPad0);
            return k.ToString();
        }
    }

    // Zone qui reçoit le clavier en mode contrôle et dessine les touches.
    class ZonePilote : Control
    {
        public List<Liaison> Liaisons = new List<Liaison>();
        public List<Keys> Appuyees = new List<Keys>();
        public bool Actif;
        public string Message;

        public ZonePilote()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = true;
        }

        // Toutes les touches (flèches, Espace, Tab...) arrivent ici au lieu de déplacer le focus.
        protected override bool IsInputKey(Keys keyData) { return true; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float k = g.DpiX / 96f;
            g.Clear(Actif ? Color.FromArgb(18, 52, 34) : Color.FromArgb(34, 36, 40));

            string titre = Message ?? (Actif ? "MODE CONTRÔLE ACTIF   \u2014   Échap pour quitter"
                                             : "Cliquez ici (ou sur le bouton) pour piloter au clavier");
            using (var f = new Font("Segoe UI", 12f, FontStyle.Bold))
                TextRenderer.DrawText(g, titre, f, new Rectangle(0, (int)(10 * k), Width, (int)(30 * k)),
                    (Actif || Message != null) ? Color.White : Color.Silver,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            var liste = Liaisons.Where(x => x.Touche != Keys.None).ToList();
            if (liste.Count == 0)
            {
                using (var f = new Font("Segoe UI", 10f))
                    TextRenderer.DrawText(g, "Aucune touche configurée (tableau de droite).", f, ClientRectangle, Color.Silver,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            int L = (int)(100 * k), H = (int)(80 * k), ecart = (int)(12 * k), haut = (int)(50 * k);
            int parLigne = Math.Max(1, (Width - ecart) / (L + ecart));
            int lignes = (liste.Count + parLigne - 1) / parLigne;
            int y0 = haut + Math.Max(0, (Height - haut - lignes * (H + ecart)) / 2);

            using (var fGrand = new Font("Segoe UI", 18f, FontStyle.Bold))
            using (var fPetit = new Font("Segoe UI", 9f))
            {
                for (int i = 0; i < liste.Count; i++)
                {
                    int ligne = i / parLigne, col = i % parLigne;
                    int dansLigne = Math.Min(parLigne, liste.Count - ligne * parLigne);
                    int x0 = (Width - (dansLigne * (L + ecart) - ecart)) / 2;
                    var r = new Rectangle(x0 + col * (L + ecart), y0 + ligne * (H + ecart), L, H);
                    bool on = Appuyees.Contains(liste[i].Touche);

                    Color fond = on ? Color.FromArgb(46, 204, 113) : Color.FromArgb(56, 60, 66);
                    Color bord = on ? Color.FromArgb(150, 255, 190) : (Actif ? Color.FromArgb(70, 140, 95) : Color.FromArgb(82, 86, 94));
                    using (var chemin = Arrondi(r, (int)(10 * k)))
                    using (var b = new SolidBrush(fond))
                    using (var p = new Pen(bord, 2f * k))
                    {
                        g.FillPath(b, chemin);
                        g.DrawPath(p, chemin);
                    }
                    TextRenderer.DrawText(g, NomsTouches.Nom(liste[i].Touche), fGrand,
                        new Rectangle(r.X, r.Y + (int)(4 * k), r.Width, (int)(42 * k)), on ? Color.Black : Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    TextRenderer.DrawText(g, liste[i].Appui, fPetit,
                        new Rectangle(r.X + 4, r.Y + (int)(46 * k), r.Width - 8, (int)(28 * k)), on ? Color.Black : Color.Silver,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
                }
            }
        }

        static GraphicsPath Arrondi(Rectangle r, int rayon)
        {
            int d = rayon * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // Bouton qui ne prend pas le focus : cliquer dessus ne fait pas sortir du mode contrôle.
    class BoutonFixe : Button
    {
        public BoutonFixe() { SetStyle(ControlStyles.Selectable, false); }
    }

    // Curseur dessiné à la main, qui ne prend pas le focus : on peut régler la vitesse
    // à la souris sans quitter le mode contrôle. La molette marche aussi (pas de 1).
    class Curseur : Control
    {
        int valeur;
        public int Minimum = 0, Maximum = 100;
        public Color Couleur = Color.FromArgb(46, 204, 113);
        public event EventHandler ValeurChangee;

        public Curseur()
        {
            SetStyle(ControlStyles.Selectable, false);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        public int Valeur
        {
            get { return valeur; }
            set
            {
                int v = Math.Max(Minimum, Math.Min(Maximum, value));
                if (v == valeur) return;
                valeur = v;
                Invalidate();
                if (ValeurChangee != null) ValeurChangee(this, EventArgs.Empty);
            }
        }

        // Change la position affichée sans déclencher d'envoi.
        public void Afficher(int v)
        {
            valeur = Math.Max(Minimum, Math.Min(Maximum, v));
            Invalidate();
        }

        int Marge { get { return Math.Max(8, Height / 2); } }

        void Depuis(int x)
        {
            int l = Width - 2 * Marge;
            if (l <= 0) return;
            Valeur = Minimum + (int)Math.Round((double)(x - Marge) * (Maximum - Minimum) / l);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { Capture = true; Depuis(e.X); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (Capture && e.Button == MouseButtons.Left) Depuis(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            Capture = false;
            base.OnMouseUp(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int crans = e.Delta / 120;
            Valeur += crans != 0 ? crans : Math.Sign(e.Delta);
            base.OnMouseWheel(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            float k = g.DpiX / 96f;
            int m = Marge, cy = Height / 2, ep = Math.Max(4, (int)(6 * k));
            int x = m + (int)((long)(valeur - Minimum) * (Width - 2 * m) / Math.Max(1, Maximum - Minimum));
            using (var b = new SolidBrush(Color.FromArgb(205, 210, 216)))
                g.FillRectangle(b, m, cy - ep / 2, Width - 2 * m, ep);
            using (var b = new SolidBrush(Couleur))
                g.FillRectangle(b, m, cy - ep / 2, x - m, ep);
            int r = Math.Max(6, Height / 2 - (int)(4 * k));
            using (var b = new SolidBrush(Color.White))
            using (var p = new Pen(Couleur, 2.5f * k))
            {
                g.FillEllipse(b, x - r, cy - r, 2 * r, 2 * r);
                g.DrawEllipse(p, x - r, cy - r, 2 * r, 2 * r);
            }
        }
    }

    // Une vitesse réglée par commandes +1 / -1 (l'Arduino n'a pas de commande "mettre à N").
    // Envoyee = valeur que l'Arduino est censé avoir ; Consigne = valeur du curseur.
    class ReglageVitesse
    {
        public string Cle, Nom, CmdPlus, CmdMoins;
        public int Envoyee = 50, Consigne = 50;
        public readonly Queue<string> Attente = new Queue<string>();   // commandes de recalage
        public bool AJournaliser;
        public Curseur Curseur;
        public Label LblValeur;
        public string CleTelemetrie;            // champ JSON qui donne la vraie valeur (ex. "manual_speed")
        public bool SynchroAttendue;            // vrai juste après la connexion : on lira la valeur du robot
        public DateTime DernierEnvoi = DateTime.MinValue;
    }

    // Panneau qui affiche la dernière trame de télémétrie JSON reçue du robot.
    class PanneauTelemetrie : Control
    {
        public readonly List<KeyValuePair<string, string>> Valeurs = new List<KeyValuePair<string, string>>();
        public string EtatRobot;
        public DateTime DerniereTrame = DateTime.MinValue;
        public int Trames, Invalides;

        static readonly Dictionary<string, string> Noms = new Dictionary<string, string> {
            { "side", "Distance côté" }, { "front", "Distance avant" }, { "consigne", "Consigne" },
            { "error", "Erreur" }, { "turns", "Virages" }, { "loops", "Tours" },
            { "speed_right", "Moteur droit" }, { "speed_left", "Moteur gauche" },
            { "manual_speed", "Vitesse manuelle" }, { "boost_speed", "Vitesse boost" }, { "boost", "Boost" } };
        static readonly Dictionary<string, string> Unites = new Dictionary<string, string> {
            { "side", " cm" }, { "front", " cm" }, { "consigne", " cm" },
            { "speed_right", " %" }, { "speed_left", " %" }, { "manual_speed", " %" }, { "boost_speed", " %" } };

        public PanneauTelemetrie()
        {
            SetStyle(ControlStyles.Selectable, false);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            var t = new Timer { Interval = 500 };   // pour afficher « plus de trame depuis… »
            t.Tick += (s, e) => { if (Trames > 0) Invalidate(); };
            t.Start();
        }

        public static string Nom(string cle)
        {
            string n;
            return Noms.TryGetValue(cle, out n) ? n : cle;
        }

        static Color CouleurEtat(string etat)
        {
            switch ((etat ?? "").ToUpperInvariant())
            {
                case "STOP": return Color.FromArgb(192, 57, 43);
                case "FOLLOW": return Color.FromArgb(41, 128, 185);
                case "TURN": return Color.FromArgb(230, 126, 34);
                case "CONTROL": return Color.FromArgb(39, 174, 96);
                default: return Color.FromArgb(127, 140, 141);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float k = g.DpiX / 96f;
            g.Clear(Color.FromArgb(248, 249, 251));
            using (var p = new Pen(Color.FromArgb(210, 214, 220)))
                g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);

            using (var fPetit = new Font("Segoe UI", 9f))
            using (var fGras = new Font("Segoe UI", 10f, FontStyle.Bold))
            {
                if (Trames == 0)
                {
                    TextRenderer.DrawText(g, "En attente de télémétrie\u2026\n(lignes JSON { \u2026 } envoyées par le robot)", fPetit,
                        ClientRectangle, Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                    return;
                }

                int m = (int)(8 * k), y = (int)(6 * k), hLigne = (int)(22 * k);
                double age = (DateTime.Now - DerniereTrame).TotalSeconds;

                // En-tête : état du robot + fraîcheur des données
                if (EtatRobot != null)
                {
                    var tailleEtat = TextRenderer.MeasureText(EtatRobot, fGras);
                    var r = new Rectangle(m, y, tailleEtat.Width + (int)(12 * k), hLigne);
                    using (var b = new SolidBrush(CouleurEtat(EtatRobot))) g.FillRectangle(b, r);
                    TextRenderer.DrawText(g, EtatRobot, fGras, r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                string fraicheur = age > 1.5 ? "Plus de trame depuis " + (int)age + " s" : "En direct";
                if (Invalides > 0) fraicheur += "   (" + Invalides + " trame" + (Invalides > 1 ? "s" : "") + " illisible" + (Invalides > 1 ? "s" : "") + ")";
                TextRenderer.DrawText(g, fraicheur, fPetit, new Rectangle(m, y, Width - 2 * m, hLigne),
                    age > 1.5 ? Color.Firebrick : Color.ForestGreen, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                y += hLigne + (int)(6 * k);

                // Valeurs sur 2 colonnes
                int largeurCol = (Width - 3 * m) / 2;
                Color couleurValeur = age > 1.5 ? Color.Gray : Color.Black;
                for (int i = 0; i < Valeurs.Count; i++)
                {
                    int x = m + (i % 2) * (largeurCol + m);
                    int yy = y + (i / 2) * hLigne;
                    if (yy + hLigne > Height) break;
                    var cell = new Rectangle(x, yy, largeurCol, hLigne);
                    TextRenderer.DrawText(g, Nom(Valeurs[i].Key), fPetit, cell, Color.DimGray, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    TextRenderer.DrawText(g, Valeurs[i].Value, fGras, cell, couleurValeur, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                    if (i % 2 == 1 || i == Valeurs.Count - 1)
                        using (var p = new Pen(Color.FromArgb(232, 234, 238)))
                            g.DrawLine(p, m, yy + hLigne - 1, Width - m, yy + hLigne - 1);
                }
            }
        }

        public static string Formater(string cle, object v)
        {
            string texte;
            if (v == null) texte = "\u2014";
            else if (v is bool) texte = (bool)v ? "oui" : "non";
            else if (v is string) texte = (string)v;
            else if (v is int || v is long || v is decimal || v is double || v is float)
                texte = Convert.ToDecimal(v).ToString("0.##", CultureInfo.GetCultureInfo("fr-FR"));
            else texte = "\u2026";
            string u;
            if (!(v is bool) && v != null && Unites.TryGetValue(cle, out u)) texte += u;
            return texte;
        }
    }

    class Fenetre : Form
    {
        readonly string fichierConfig = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "hc05_pilote.cfg");
        readonly List<Liaison> liaisons = new List<Liaison>();
        SerialPort port;
        string finLigne = "\n";
        readonly StringBuilder rx = new StringBuilder();
        DateTime dernierRx = DateTime.Now;
        bool modeControle;
        Liaison capture;
        bool chargement;
        string portSauve = "", vitesseSauvee = "9600", finSauvee = "LF";

        readonly List<ReglageVitesse> reglages = new List<ReglageVitesse> {
            new ReglageVitesse { Cle = "manuelle", Nom = "Vitesse manuelle", CmdPlus = "plusmanual", CmdMoins = "minusmanual", CleTelemetrie = "manual_speed" },
            new ReglageVitesse { Cle = "boost", Nom = "Vitesse boost", CmdPlus = "addboost", CmdMoins = "minusboost", CleTelemetrie = "boost_speed" } };
        DateTime heureConnexion;
        readonly JavaScriptSerializer json = new JavaScriptSerializer();
        PanneauTelemetrie telemetrie;
        CheckBox chkTelemetrie;
        const int VitesseMin = 0, VitesseMax = 100;

        // Télémétrie demandée par l'appli (commande « data ») : avec SoftwareSerial, le robot ne sait pas
        // recevoir pendant qu'il émet. On n'envoie donc rien d'autre tant que la trame demandée n'est
        // pas arrivée (les commandes attendent dans enAttenteEnvoi), et on ne demande rien pendant
        // qu'on pilote. Si le robot envoie sa télémétrie tout seul, on ne la demande plus.
        const int PeriodeDemandeMs = 1000, DelaiReponseMs = 700, CalmeAvantDemandeMs = 1000;
        bool attenteTrame, robotPousse;
        DateTime debutAttente, derniereDemande, dernierEnvoiCommande, premiereNonDemandee;
        int tramesNonDemandees;
        readonly Queue<string> enAttenteEnvoi = new Queue<string>();
        int prochainReglage;
        int delaiVitesse = 40;   // ms entre deux commandes +1/-1 (laisse respirer l'Arduino)

        ComboBox cbPort, cbVitesse, cbFin;
        Button btnConnexion;
        Label lblEtat;
        BoutonFixe btnMode;
        ZonePilote zone;
        TextBox txtJournal, txtManuel;
        DataGridView grille;
        SplitContainer split;

        public Fenetre()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "HC-05 Pilote";
            Font = new Font("Segoe UI", 9.75f);
            ClientSize = new Size(1040, 720);
            MinimumSize = new Size(860, 620);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            Icon logo = ChargerLogo();
            if (logo != null) Icon = logo;

            ChargerConfig();

            // ---- Barre du haut : connexion ----
            var haut = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8, 8, 8, 4) };
            cbPort = new ComboBox { Width = 90 };
            var btnRafraichir = new Button { Text = "\u21BB", Width = 34, Height = 27 };
            cbVitesse = new ComboBox { Width = 80 };
            cbVitesse.Items.AddRange(new object[] { "9600", "19200", "38400", "57600", "115200" });
            cbVitesse.Text = vitesseSauvee;
            cbFin = new ComboBox { Width = 80, DropDownStyle = ComboBoxStyle.DropDownList };
            cbFin.Items.AddRange(new object[] { "LF", "CRLF", "CR", "Aucune" });
            cbFin.SelectedItem = cbFin.Items.Contains(finSauvee) ? finSauvee : "LF";
            MajFinLigne();
            btnConnexion = new Button { Text = "Connecter", Width = 110, Height = 27 };
            lblEtat = new Label { AutoSize = true, Text = "Déconnecté", ForeColor = Color.DimGray, Margin = new Padding(12, 7, 3, 3) };
            var aideHaut = new ToolTip { AutoPopDelay = 20000 };
            aideHaut.SetToolTip(btnRafraichir, "Actualiser la liste des ports");
            aideHaut.SetToolTip(cbVitesse,
                "Sans effet sur un port Bluetooth (HC-05 appairé) : la vitesse qui compte est celle\n" +
                "entre le HC-05 et l'Arduino, fixée par le HC-05 (9600 d'usine) et par begin() dans le sketch.\n" +
                "Ne sert que pour un adaptateur USB-série branché par fil.");
            if (logo != null)
            {
                int t = (int)(28 * DeviceDpi / 96f);
                haut.Controls.Add(new PictureBox {
                    Image = new Icon(logo, t, t).ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom,
                    Width = 28, Height = 28, Margin = new Padding(2, 0, 4, 0) });
            }
            haut.Controls.AddRange(new Control[] {
                Etiquette("Port"), cbPort, btnRafraichir, Etiquette("Vitesse"), cbVitesse,
                Etiquette("Fin de ligne"), cbFin, btnConnexion, lblEtat });

            // ---- Gauche : pilotage + journal ----
            var gauche = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(8, 4, 4, 8) };
            gauche.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            gauche.RowStyles.Add(new RowStyle(SizeType.Absolute, 36 * reglages.Count + 6));
            gauche.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            gauche.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            gauche.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));
            gauche.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            btnMode = new BoutonFixe { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 11f, FontStyle.Bold) };
            zone = new ZonePilote { Dock = DockStyle.Fill, Liaisons = liaisons, Margin = new Padding(3, 6, 3, 6) };
            txtJournal = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill,
                                       Font = new Font("Consolas", 9.5f), BackColor = Color.White };
            var manuel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = new Padding(0) };
            manuel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            manuel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            txtManuel = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(3, 5, 3, 3) };
            var btnEnvoyer = new Button { Text = "Envoyer le texte", Dock = DockStyle.Fill };
            manuel.Controls.Add(txtManuel, 0, 0);
            manuel.Controls.Add(btnEnvoyer, 1, 0);
            // Curseurs de vitesse
            var vitesses = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = reglages.Count, Margin = new Padding(0, 4, 0, 0) };
            vitesses.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
            vitesses.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            vitesses.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 52));
            vitesses.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            var bulle = new ToolTip();
            for (int i = 0; i < reglages.Count; i++)
            {
                var r = reglages[i];
                vitesses.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
                r.Curseur = new Curseur { Dock = DockStyle.Fill, Minimum = VitesseMin, Maximum = VitesseMax,
                                          Couleur = i == 0 ? Color.FromArgb(46, 204, 113) : Color.FromArgb(230, 126, 34) };
                r.Curseur.Afficher(r.Consigne);
                r.LblValeur = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight,
                                          Font = new Font("Segoe UI", 11f, FontStyle.Bold), Text = r.Consigne.ToString() };
                var btnRecaler = new BoutonFixe { Text = "Recaler", Dock = DockStyle.Fill, Margin = new Padding(8, 4, 0, 4) };
                bulle.SetToolTip(btnRecaler, "Force l'Arduino à cette valeur : envoie " + (VitesseMax - VitesseMin) + " × " + r.CmdMoins +
                                             " puis autant de " + r.CmdPlus + " que nécessaire.");
                bulle.SetToolTip(r.Curseur, "Glisser ou molette. Envoie " + r.CmdPlus + " / " + r.CmdMoins + " (pas de 1).");
                var rr = r;
                r.Curseur.ValeurChangee += (s, e) => { rr.Consigne = rr.Curseur.Valeur; rr.LblValeur.Text = rr.Consigne.ToString(); };
                btnRecaler.Click += (s, e) => Recaler(rr);
                vitesses.Controls.Add(new Label { Text = r.Nom, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, i);
                vitesses.Controls.Add(r.Curseur, 1, i);
                vitesses.Controls.Add(r.LblValeur, 2, i);
                vitesses.Controls.Add(btnRecaler, 3, i);
            }

            gauche.Controls.Add(btnMode, 0, 0);
            gauche.Controls.Add(vitesses, 0, 1);
            gauche.Controls.Add(zone, 0, 2);
            var enteteJournal = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = new Padding(0), WrapContents = false };
            enteteJournal.Controls.Add(new Label { Text = "Journal  ( > envoyé   < reçu )", AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(3, 8, 20, 0) });
            chkTelemetrie = new CheckBox { Text = "Afficher aussi la télémétrie (JSON)", AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(3, 6, 3, 0) };
            enteteJournal.Controls.Add(chkTelemetrie);
            gauche.Controls.Add(enteteJournal, 0, 3);
            gauche.Controls.Add(txtJournal, 0, 4);
            gauche.Controls.Add(manuel, 0, 5);

            // ---- Droite : télémétrie + configuration des touches ----
            var droite = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(4, 4, 8, 8) };
            droite.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            droite.RowStyles.Add(new RowStyle(SizeType.Absolute, 176));
            droite.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            droite.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            droite.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            droite.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            var titreTelemetrie = new Label { Text = "Télémétrie du robot", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
                                              Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };
            telemetrie = new PanneauTelemetrie { Dock = DockStyle.Fill };
            var titre = new Label { Text = "Touches \u2192 commandes envoyées", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
                                    Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };
            grille = new DataGridView {
                Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
                RowHeadersVisible = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.CellSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = SystemColors.Window,
                EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize };
            grille.RowTemplate.Height = (int)(26 * DeviceDpi / 96f);
            grille.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Touche", ReadOnly = true, FillWeight = 28 });
            grille.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "À l'appui", FillWeight = 36 });
            grille.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Au relâchement", FillWeight = 36 });
            grille.Columns[0].DefaultCellStyle.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            grille.Columns[0].DefaultCellStyle.BackColor = Color.FromArgb(242, 244, 247);
            foreach (DataGridViewColumn c in grille.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;

            var boutons = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 0) };
            var btnAjouter = new Button { Text = "Ajouter", AutoSize = true };
            var btnTouche = new Button { Text = "Changer la touche", AutoSize = true };
            var btnSupprimer = new Button { Text = "Supprimer", AutoSize = true };
            var btnDefaut = new Button { Text = "Par défaut", AutoSize = true };
            boutons.Controls.AddRange(new Control[] { btnAjouter, btnTouche, btnSupprimer, btnDefaut });
            var aide = new Label { Dock = DockStyle.Fill, ForeColor = Color.DimGray, Text =
                "Double-clic sur une touche pour la changer, clic dans une commande pour la modifier. " +
                "Relâchement vide = rien n'est envoyé." };
            droite.Controls.Add(titreTelemetrie, 0, 0);
            droite.Controls.Add(telemetrie, 0, 1);
            droite.Controls.Add(titre, 0, 2);
            droite.Controls.Add(grille, 0, 3);
            droite.Controls.Add(boutons, 0, 4);
            droite.Controls.Add(aide, 0, 5);

            split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel2 };
            split.Panel1.Controls.Add(gauche);
            split.Panel2.Controls.Add(droite);
            Controls.Add(split);
            Controls.Add(haut);

            // ---- Événements ----
            btnRafraichir.Click += (s, e) => RemplirPorts();
            btnConnexion.Click += (s, e) => BasculerConnexion();
            cbFin.SelectedIndexChanged += (s, e) => { MajFinLigne(); Sauver(); };
            btnMode.Click += (s, e) => { if (modeControle) DesactiverMode(true); else ActiverMode(); };
            zone.MouseDown += (s, e) => { if (!modeControle && capture == null) ActiverMode(); };
            zone.Leave += (s, e) => { AnnulerCapture(); DesactiverMode(true); };
            Deactivate += (s, e) => { AnnulerCapture(); DesactiverMode(true); };
            btnEnvoyer.Click += (s, e) => EnvoyerManuel();
            txtManuel.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; EnvoyerManuel(); } };

            grille.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0 && e.ColumnIndex == 0) DemarrerCapture(LiaisonDe(e.RowIndex)); };
            grille.CellValueChanged += GrilleModifiee;
            btnAjouter.Click += (s, e) =>
            {
                var l = new Liaison();
                liaisons.Add(l);
                RemplirGrille(l);
                DemarrerCapture(l);
            };
            btnTouche.Click += (s, e) => { var r = grille.CurrentRow; if (r != null) DemarrerCapture(r.Tag as Liaison); };
            btnSupprimer.Click += (s, e) =>
            {
                var r = grille.CurrentRow;
                if (r == null) return;
                liaisons.Remove(r.Tag as Liaison);
                RemplirGrille(null);
                Sauver();
            };
            btnDefaut.Click += (s, e) =>
            {
                if (MessageBox.Show(this, "Remettre les touches par défaut (ZQSD + Espace) ?", Text,
                                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                Defauts();
                RemplirGrille(null);
                Sauver();
            };

            var minuterie = new Timer { Interval = 100 };
            minuterie.Tick += (s, e) => { ViderRx(false); DemanderTelemetrie(); };
            minuterie.Start();

            // hc05-pilote --demo : simule la télémétrie du robot (pour essayer l'appli sans robot)
            if (Environment.GetCommandLineArgs().Skip(1).Any(a => a.Equals("--demo", StringComparison.OrdinalIgnoreCase)))
            {
                var hasard = new Random();
                int n = 0;
                var demo = new Timer { Interval = 100 };
                demo.Tick += (s, e) =>
                {
                    n++;
                    string[] etats = { "STOP", "FOLLOW", "TURN", "CONTROL" };
                    string trame = "{\"state\":\"" + etats[(n / 40) % 4] + "\",\"side\":" + (30 + hasard.Next(-5, 6)) +
                        ",\"front\":" + (60 + (n % 50)) + ",\"consigne\":30,\"error\":" + hasard.Next(-10, 11) +
                        ",\"turns\":" + ((n / 40) % 4) + ",\"loops\":" + (n / 160) + ",\"speed_right\":50,\"speed_left\":48" +
                        ",\"manual_speed\":50,\"boost_speed\":80,\"boost\":" + ((n / 25) % 2 == 0 ? "false" : "true") + "}";
                    if (n % 37 == 0) trame = trame.Substring(0, trame.Length / 2);   // trame abîmée, comme sur une vraie liaison
                    RecevoirLigne(trame);
                };
                demo.Start();
                Text += "  (démo : télémétrie simulée)";
            }

            var minuterieVitesse = new Timer { Interval = delaiVitesse };
            minuterieVitesse.Tick += (s, e) => PasVitesse();
            minuterieVitesse.Start();

            Load += (s, e) =>
            {
                split.SplitterDistance = Math.Max(300, split.Width - (int)(420 * DeviceDpi / 96f));
                RemplirPorts();
                RemplirGrille(null);
                MajBoutonMode();
                ActiveControl = btnConnexion;
                Journal("Prêt. Connectez-vous, puis cliquez sur la zone de pilotage.");
            };
            Shown += (s, e) =>
            {
                // Windows sélectionne le texte des listes à l'affichage : on enlève ce surlignage.
                cbPort.Select(cbPort.Text.Length, 0);
                cbVitesse.Select(cbVitesse.Text.Length, 0);
            };
            FormClosing += (s, e) =>
            {
                DesactiverMode(true);
                Sauver();
                var p = port;
                port = null;
                if (p != null) { try { p.DataReceived -= PortDonnees; p.Close(); } catch { } }
            };

            ResumeLayout(false);
            PerformLayout();
        }

        // Logo intégré à l'exe à la compilation (build.bat : /resource:logo.ico).
        static Icon ChargerLogo()
        {
            try
            {
                using (var s = typeof(Fenetre).Assembly.GetManifestResourceStream("Hc05Pilote.logo.ico"))
                    return s == null ? null : new Icon(s);
            }
            catch { return null; }
        }

        static Label Etiquette(string t)
        {
            return new Label { Text = t, AutoSize = true, Margin = new Padding(10, 7, 2, 0) };
        }

        // ================= Mode contrôle =================

        void ActiverMode()
        {
            AnnulerCapture();
            grille.EndEdit();
            modeControle = true;
            zone.Actif = true;
            zone.Appuyees.Clear();
            zone.Focus();
            MajBoutonMode();
            zone.Invalidate();
        }

        // envoyer = true : envoie les commandes de relâchement des touches encore appuyées (sécurité : le robot s'arrête).
        void DesactiverMode(bool envoyer)
        {
            if (!modeControle) return;
            if (envoyer)
            {
                var aEnvoyer = zone.Appuyees.Select(x => Trouver(x)).Where(l => l != null && l.Relache.Length > 0)
                                            .Select(l => l.Relache).Distinct().ToList();
                foreach (var c in aEnvoyer) Envoyer(c);
            }
            zone.Appuyees.Clear();
            modeControle = false;
            zone.Actif = false;
            MajBoutonMode();
            zone.Invalidate();
        }

        void MajBoutonMode()
        {
            if (modeControle)
            {
                btnMode.Text = "\u25A0   Quitter le mode contrôle (Échap)";
                btnMode.BackColor = Color.FromArgb(46, 204, 113);
            }
            else
            {
                btnMode.Text = "\u25B6   Activer le mode contrôle";
                btnMode.BackColor = SystemColors.Control;
                btnMode.UseVisualStyleBackColor = true;
            }
        }

        Liaison Trouver(Keys k)
        {
            if (k == Keys.None) return null;
            return liaisons.FirstOrDefault(l => l.Touche == k);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (capture != null && zone.Focused)
            {
                e.Handled = e.SuppressKeyPress = true;
                FinirCapture(e.KeyCode);
                return;
            }
            if (modeControle && zone.Focused)
            {
                e.Handled = e.SuppressKeyPress = true;
                if (e.KeyCode == Keys.Escape) { DesactiverMode(true); return; }
                var l = Trouver(e.KeyCode);
                if (l == null || zone.Appuyees.Contains(e.KeyCode)) return;   // touche inconnue ou répétition automatique
                zone.Appuyees.Add(e.KeyCode);
                Envoyer(l.Appui);
                zone.Invalidate();
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (modeControle && zone.Focused)
            {
                e.Handled = true;
                if (!zone.Appuyees.Remove(e.KeyCode)) return;
                if (zone.Appuyees.Count > 0)
                {
                    // Une autre touche est encore tenue : on reprend sa commande (ex. lâcher D en gardant Z -> AVANT).
                    var autre = Trouver(zone.Appuyees[zone.Appuyees.Count - 1]);
                    if (autre != null) Envoyer(autre.Appui);
                }
                else
                {
                    var l = Trouver(e.KeyCode);
                    if (l != null) Envoyer(l.Relache);
                }
                zone.Invalidate();
                return;
            }
            base.OnKeyUp(e);
        }

        // ================= Configuration des touches =================

        void DemarrerCapture(Liaison l)
        {
            if (l == null) return;
            DesactiverMode(true);
            grille.EndEdit();
            capture = l;
            zone.Message = "Appuyez sur la touche pour « " + (l.Appui.Length > 0 ? l.Appui : "nouvelle commande") + " »   (Échap = annuler)";
            zone.Focus();
            zone.Invalidate();
        }

        void FinirCapture(Keys k)
        {
            var l = capture;
            if (k == Keys.Escape) { AnnulerCapture(); return; }
            var deja = liaisons.FirstOrDefault(x => x != l && x.Touche == k);
            if (deja != null)
            {
                zone.Message = "« " + NomsTouches.Nom(k) + " » est déjà utilisée (" + deja.Appui + "). Autre touche, ou Échap.";
                zone.Invalidate();
                return;
            }
            l.Touche = k;
            capture = null;
            zone.Message = null;
            RemplirGrille(l);
            Sauver();
            if (l.Appui.Length == 0 && grille.CurrentRow != null)
            {
                // Nouvelle touche : on enchaîne directement sur la saisie de sa commande.
                grille.CurrentCell = grille.CurrentRow.Cells[1];
                grille.Focus();
                grille.BeginEdit(true);
            }
        }

        void AnnulerCapture()
        {
            if (capture == null) return;
            capture = null;
            zone.Message = null;
            zone.Invalidate();
        }

        Liaison LiaisonDe(int ligne)
        {
            return ligne >= 0 && ligne < grille.Rows.Count ? grille.Rows[ligne].Tag as Liaison : null;
        }

        void RemplirGrille(Liaison aSelectionner)
        {
            chargement = true;
            grille.Rows.Clear();
            foreach (var l in liaisons)
            {
                int i = grille.Rows.Add(NomsTouches.Nom(l.Touche), l.Appui, l.Relache);
                grille.Rows[i].Tag = l;
                if (l == aSelectionner) grille.CurrentCell = grille.Rows[i].Cells[0];
            }
            chargement = false;
            zone.Invalidate();
        }

        void GrilleModifiee(object sender, DataGridViewCellEventArgs e)
        {
            if (chargement || e.RowIndex < 0) return;
            var l = LiaisonDe(e.RowIndex);
            if (l == null) return;
            var cellule = grille.Rows[e.RowIndex].Cells[e.ColumnIndex];
            string v = Convert.ToString(cellule.Value).Trim();
            if (v.Contains("|"))
            {
                v = v.Replace("|", "");
                chargement = true;
                cellule.Value = v;
                chargement = false;
                Journal("Le caractère | n'est pas autorisé dans une commande, il a été retiré.");
            }
            if (e.ColumnIndex == 1) l.Appui = v;
            else if (e.ColumnIndex == 2) l.Relache = v;
            Sauver();
            zone.Invalidate();
        }

        void Defauts()
        {
            liaisons.Clear();
            liaisons.Add(new Liaison { Touche = Keys.Z, Appui = "AVANT", Relache = "STOP" });
            liaisons.Add(new Liaison { Touche = Keys.Q, Appui = "GAUCHE", Relache = "STOP" });
            liaisons.Add(new Liaison { Touche = Keys.S, Appui = "ARRIERE", Relache = "STOP" });
            liaisons.Add(new Liaison { Touche = Keys.D, Appui = "DROITE", Relache = "STOP" });
            liaisons.Add(new Liaison { Touche = Keys.Space, Appui = "STOP", Relache = "" });
        }

        void ChargerConfig()
        {
            liaisons.Clear();
            if (!File.Exists(fichierConfig)) { Defauts(); return; }
            try
            {
                foreach (var brut in File.ReadAllLines(fichierConfig, Encoding.UTF8))
                {
                    var ligne = brut.Trim();
                    if (ligne.Length == 0 || ligne.StartsWith("#")) continue;
                    int eg = ligne.IndexOf('=');
                    if (eg < 0) continue;
                    string cle = ligne.Substring(0, eg).Trim().ToLowerInvariant();
                    string val = ligne.Substring(eg + 1);
                    switch (cle)
                    {
                        case "port": portSauve = val.Trim(); break;
                        case "vitesse": vitesseSauvee = val.Trim(); break;
                        case "fin": finSauvee = val.Trim(); break;
                        case "delai_vitesse_ms":
                            int d;
                            if (int.TryParse(val.Trim(), out d)) delaiVitesse = Math.Max(5, Math.Min(1000, d));
                            break;
                        default:
                            foreach (var r in reglages)
                            {
                                int v;
                                if (cle == "vitesse_" + r.Cle && int.TryParse(val.Trim(), out v))
                                    r.Envoyee = r.Consigne = Math.Max(VitesseMin, Math.Min(VitesseMax, v));
                                else if (cle == "cmd_" + r.Cle + "_plus" && val.Trim().Length > 0) r.CmdPlus = val.Trim();
                                else if (cle == "cmd_" + r.Cle + "_moins" && val.Trim().Length > 0) r.CmdMoins = val.Trim();
                            }
                            break;
                        case "touche":
                            var m = val.Split('|');
                            Keys k;
                            if (Enum.TryParse(m[0].Trim(), true, out k) && Trouver(k) == null)
                                liaisons.Add(new Liaison { Touche = k, Appui = m.Length > 1 ? m[1].Trim() : "", Relache = m.Length > 2 ? m[2].Trim() : "" });
                            break;
                    }
                }
            }
            catch (Exception) { Defauts(); }
        }

        void Sauver()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# HC-05 Pilote - configuration (modifiable aussi a la main)");
            sb.AppendLine("# touche=NomDeTouche|commande a l'appui|commande au relachement");
            sb.AppendLine("port=" + portSauve);
            sb.AppendLine("vitesse=" + vitesseSauvee);
            sb.AppendLine("fin=" + Convert.ToString(cbFin != null ? cbFin.SelectedItem : finSauvee));
            sb.AppendLine("# vitesses : derniere valeur connue de l'Arduino, et commandes +1 / -1");
            foreach (var r in reglages)
            {
                sb.AppendLine("vitesse_" + r.Cle + "=" + r.Envoyee);
                sb.AppendLine("cmd_" + r.Cle + "_plus=" + r.CmdPlus);
                sb.AppendLine("cmd_" + r.Cle + "_moins=" + r.CmdMoins);
            }
            sb.AppendLine("delai_vitesse_ms=" + delaiVitesse);
            foreach (var l in liaisons)
                if (l.Touche != Keys.None) sb.AppendLine("touche=" + l.Touche + "|" + l.Appui + "|" + l.Relache);
            try { File.WriteAllText(fichierConfig, sb.ToString(), new UTF8Encoding(false)); }
            catch (Exception ex) { Journal("Impossible d'enregistrer la configuration : " + ex.Message); }
        }

        // ================= Port série =================

        void RemplirPorts()
        {
            string actuel = cbPort.Text.Trim();
            var ports = SerialPort.GetPortNames().Distinct().OrderBy(x => NumeroPort(x)).ToArray();
            cbPort.Items.Clear();
            cbPort.Items.AddRange(ports);
            if (actuel.Length == 0)
            {
                if (portSauve.Length > 0) actuel = portSauve;
                else actuel = new[] { "COM5", "COM4" }.FirstOrDefault(p => ports.Contains(p)) ?? ports.FirstOrDefault() ?? "";
            }
            cbPort.Text = actuel;
        }

        static int NumeroPort(string nom)
        {
            int n;
            return int.TryParse(new string(nom.Where(c => char.IsDigit(c)).ToArray()), out n) ? n : 0;
        }

        void MajFinLigne()
        {
            switch (Convert.ToString(cbFin.SelectedItem))
            {
                case "CRLF": finLigne = "\r\n"; break;
                case "CR": finLigne = "\r"; break;
                case "Aucune": finLigne = ""; break;
                default: finLigne = "\n"; break;
            }
        }

        async void BasculerConnexion()
        {
            if (port != null) { Deconnecter("Déconnecté", true); return; }

            string nom = cbPort.Text.Trim().ToUpperInvariant();
            if (nom.Length > 0 && nom.All(c => char.IsDigit(c))) nom = "COM" + nom;
            if (nom.Length == 0) { MessageBox.Show(this, "Choisissez un port (ex. COM5).", Text); return; }
            int vitesse;
            if (!int.TryParse(cbVitesse.Text.Trim(), out vitesse) || vitesse <= 0) { MessageBox.Show(this, "Vitesse invalide.", Text); return; }

            // Sans ça, le texte sélectionné reste surligné en bleu (illisible) quand la liste est grisée.
            cbPort.Text = nom;
            cbPort.Select(cbPort.Text.Length, 0);
            cbVitesse.Select(cbVitesse.Text.Length, 0);

            var p = new SerialPort(nom, vitesse, Parity.None, 8, StopBits.One);
            p.Encoding = Encoding.UTF8;
            p.WriteTimeout = 1000;
            p.ReadTimeout = 500;
            p.DataReceived += PortDonnees;

            btnConnexion.Enabled = cbPort.Enabled = cbVitesse.Enabled = false;
            Etat("Connexion à " + nom + "\u2026", Color.DarkOrange);
            try
            {
                await Task.Run(() => p.Open());   // l'ouverture Bluetooth peut prendre quelques secondes
            }
            catch (Exception ex)
            {
                p.Dispose();
                Etat("Échec de connexion", Color.Firebrick);
                Journal("Impossible d'ouvrir " + nom + " : " + ex.Message);
                Journal("  -> Port déjà utilisé (moniteur série Arduino ?), HC-05 éteint, ou mauvais port (essayez COM4 <-> COM5).");
                btnConnexion.Enabled = cbPort.Enabled = cbVitesse.Enabled = true;
                return;
            }
            if (IsDisposed) { try { p.Close(); } catch { } return; }

            port = p;
            heureConnexion = DateTime.Now;
            lignesIllisibles = 0;
            alerteIllisible = false;
            attenteTrame = robotPousse = false;
            enAttenteEnvoi.Clear();
            tramesNonDemandees = 0;
            derniereDemande = dernierEnvoiCommande = DateTime.MinValue;
            foreach (var r in reglages) r.SynchroAttendue = true;   // on attend la 1re trame pour lire les vraies vitesses
            cbPort.Text = nom;
            btnConnexion.Text = "Déconnecter";
            btnConnexion.Enabled = true;
            Etat("Connecté à " + nom + " (" + vitesse + " bauds)", Color.ForestGreen);
            Journal("Connecté à " + nom + ".");
            portSauve = nom;
            vitesseSauvee = vitesse.ToString();
            Sauver();
        }

        // proprement = true : envoie d'abord les commandes de relâchement (arrêt du robot).
        void Deconnecter(string raison, bool proprement)
        {
            DesactiverMode(proprement);
            if (proprement) FinAttenteTrame();   // envoie les commandes d'arrêt qui attendaient
            attenteTrame = false;
            enAttenteEnvoi.Clear();
            var p = port;
            port = null;
            foreach (var r in reglages)
            {
                if (r.Attente.Count > 0)
                {
                    r.Attente.Clear();
                    Journal(r.Nom + " : recalage interrompu, refaites « Recaler » après reconnexion.");
                }
            }
            if (p != null)
            {
                p.DataReceived -= PortDonnees;
                Task.Run(() => { try { p.Close(); p.Dispose(); } catch { } });
            }
            btnConnexion.Text = "Connecter";
            btnConnexion.Enabled = cbPort.Enabled = cbVitesse.Enabled = true;
            Etat(raison, proprement ? Color.DimGray : Color.Firebrick);
            Journal(raison + ".");
        }

        // Envoie une commande, ou la met en attente si le robot est en train d'envoyer la trame demandée.
        // Renvoie false si non connecté ou en cas d'erreur.
        bool EcrirePort(string cmd)
        {
            if (port == null || !port.IsOpen) return false;
            dernierEnvoiCommande = DateTime.Now;
            if (attenteTrame) { enAttenteEnvoi.Enqueue(cmd); return true; }
            return EcrireBrut(cmd);
        }

        bool EcrireBrut(string cmd)
        {
            if (port == null || !port.IsOpen) return false;
            try
            {
                port.Write(cmd + finLigne);
                return true;
            }
            catch (Exception ex)
            {
                Journal("Erreur d'envoi : " + ex.Message);
                Deconnecter("Connexion perdue", false);
                return false;
            }
        }

        void Envoyer(string cmd)
        {
            if (string.IsNullOrEmpty(cmd)) return;
            if (port == null || !port.IsOpen) { Journal("(non connecté) " + cmd); return; }
            if (!EcrirePort(cmd)) return;
            Journal("> " + cmd);

            // Une touche (ou le texte libre) qui envoie une commande de vitesse fait aussi bouger le curseur.
            foreach (var r in reglages)
            {
                int pas = cmd == r.CmdPlus ? 1 : (cmd == r.CmdMoins ? -1 : 0);
                if (pas == 0) continue;
                r.Envoyee = Math.Max(VitesseMin, Math.Min(VitesseMax, r.Envoyee + pas));
                r.Consigne = Math.Max(VitesseMin, Math.Min(VitesseMax, r.Consigne + pas));
                r.Curseur.Afficher(r.Consigne);
                r.LblValeur.Text = r.Consigne.ToString();
                r.AJournaliser = false;
                r.DernierEnvoi = DateTime.Now;
                Sauver();
            }
        }

        // ================= Vitesses =================

        // Appelé toutes les delaiVitesse ms : envoie au plus UNE commande +1/-1 pour rapprocher
        // l'Arduino de la valeur des curseurs (les deux curseurs passent à tour de rôle).
        void PasVitesse()
        {
            if (port == null || attenteTrame) return;   // le robot répond à « data » : on attend
            for (int i = 0; i < reglages.Count; i++)
            {
                var r = reglages[(prochainReglage + i) % reglages.Count];
                if (r.SynchroAttendue)
                {
                    // Juste après la connexion, on attend la télémétrie pour connaître la vraie vitesse.
                    // Sans télémétrie au bout de 1,5 s, on fait confiance à la dernière valeur mémorisée.
                    if ((DateTime.Now - heureConnexion).TotalSeconds < 1.5) continue;
                    r.SynchroAttendue = false;
                }
                string cmd = null;
                int apres = r.Envoyee;
                if (r.Attente.Count > 0) cmd = r.Attente.Peek();
                else if (r.Envoyee < r.Consigne) { cmd = r.CmdPlus; apres = r.Envoyee + 1; }
                else if (r.Envoyee > r.Consigne) { cmd = r.CmdMoins; apres = r.Envoyee - 1; }

                if (cmd == null)
                {
                    if (r.AJournaliser)
                    {
                        r.AJournaliser = false;
                        Journal("> " + r.Nom + " = " + r.Envoyee);
                        Sauver();
                    }
                    continue;
                }
                if (!EcrirePort(cmd)) return;
                if (r.Attente.Count > 0) r.Attente.Dequeue(); else r.Envoyee = apres;
                r.AJournaliser = true;
                r.DernierEnvoi = DateTime.Now;
                prochainReglage = (prochainReglage + i + 1) % reglages.Count;
                return;
            }
        }

        // L'Arduino ne sait pas « mettre à N » : on le descend à 0 (assez de « moins » quelle que soit
        // sa valeur), puis on remonte jusqu'à la valeur du curseur.
        void Recaler(ReglageVitesse r)
        {
            if (port == null) { Journal("Connectez-vous d'abord pour recaler " + r.Nom.ToLowerInvariant() + "."); return; }
            r.Attente.Clear();
            for (int i = 0; i < VitesseMax - VitesseMin; i++) r.Attente.Enqueue(r.CmdMoins);
            for (int i = 0; i < r.Consigne - VitesseMin; i++) r.Attente.Enqueue(r.CmdPlus);
            r.Envoyee = r.Consigne;
            Journal(r.Nom + " : recalage à " + r.Consigne + " (" + r.Attente.Count + " commandes, environ " +
                    Math.Ceiling(r.Attente.Count * Math.Max(delaiVitesse, 16) / 1000.0) + " s)\u2026");
        }

        // Appelé toutes les 100 ms : demande une trame quand personne ne pilote.
        void DemanderTelemetrie()
        {
            if (port == null || robotPousse) return;
            var maintenant = DateTime.Now;
            if (attenteTrame)
            {
                if ((maintenant - debutAttente).TotalMilliseconds > DelaiReponseMs) FinAttenteTrame();   // pas de réponse
                return;
            }
            bool fluxRecent = telemetrie.Trames > 0 && (maintenant - telemetrie.DerniereTrame).TotalSeconds < 5;
            int periode = fluxRecent ? PeriodeDemandeMs : 3000;   // robot muet : on redemande moins souvent
            if ((maintenant - derniereDemande).TotalMilliseconds < periode) return;
            if ((maintenant - dernierEnvoiCommande).TotalMilliseconds < CalmeAvantDemandeMs) return;   // on pilote
            if (zone.Appuyees.Count > 0) return;                                                     // touche tenue
            if (reglages.Any(r => r.Attente.Count > 0 || r.Envoyee != r.Consigne)) return;           // curseur en cours
            if (!EcrireBrut("data")) return;
            derniereDemande = debutAttente = maintenant;
            attenteTrame = true;
        }

        void FinAttenteTrame()
        {
            attenteTrame = false;
            while (enAttenteEnvoi.Count > 0)
                if (!EcrireBrut(enAttenteEnvoi.Dequeue())) break;
        }

        void TrameNonDemandee()
        {
            if (robotPousse || port == null) return;
            var maintenant = DateTime.Now;
            if (tramesNonDemandees == 0 || (maintenant - premiereNonDemandee).TotalSeconds > 2)
            {
                tramesNonDemandees = 0;
                premiereNonDemandee = maintenant;
            }
            if (++tramesNonDemandees >= 3)
            {
                robotPousse = true;
                Journal("Le robot envoie sa télémétrie tout seul : l'appli ne la demande plus.");
            }
        }

        void EnvoyerManuel()
        {
            string t = txtManuel.Text;
            if (t.Length == 0) return;
            Envoyer(t);
            txtManuel.SelectAll();
        }

        void PortDonnees(object sender, SerialDataReceivedEventArgs e)
        {
            string s;
            try { s = ((SerialPort)sender).ReadExisting(); } catch { return; }
            if (s.Length == 0) return;
            try
            {
                BeginInvoke((Action)(() =>
                {
                    rx.Append(s);
                    dernierRx = DateTime.Now;
                    ViderRx(false);
                }));
            }
            catch { }
        }

        // Affiche les lignes complètes reçues ; un reste sans fin de ligne est affiché après 300 ms de silence.
        void ViderRx(bool tout)
        {
            if (rx.Length == 0) return;
            string t = rx.ToString();
            int i;
            while ((i = t.IndexOf('\n')) >= 0)
            {
                RecevoirLigne(t.Substring(0, i));
                t = t.Substring(i + 1);
            }
            // Reste sans fin de ligne : affiché après 300 ms de silence, ou s'il devient trop long
            // (données illisibles qui arrivent en continu, sans jamais de fin de ligne).
            if (t.Length > 0 && (tout || t.Length > 300 || (DateTime.Now - dernierRx).TotalMilliseconds > 300))
            {
                RecevoirLigne(t);
                t = "";
            }
            rx.Clear().Append(t);
        }

        int lignesIllisibles;
        bool alerteIllisible;

        void RecevoirLigne(string brute)
        {
            string ligne = brute.Trim('\r', '\n', ' ', '\0');
            if (ligne.Length == 0) return;

            // Une ligne complète reçue : le robot a fini d'émettre, on peut lui reparler.
            if (attenteTrame) FinAttenteTrame();
            else if (ligne.StartsWith("{")) TrameNonDemandee();

            // Beaucoup de caractères bizarres = vitesse Arduino <-> HC-05 différente des deux côtés.
            if (EstIllisible(ligne))
            {
                lignesIllisibles++;
                if (lignesIllisibles >= 5 && !alerteIllisible)
                {
                    alerteIllisible = true;
                    Journal("!! Données reçues illisibles : la vitesse du sketch (bluetooth.begin(...)) n'est");
                    Journal("!! sans doute pas celle du HC-05 (9600 d'usine). Rien ne passe alors dans les deux sens.");
                }
                if (lignesIllisibles > 20) return;   // inutile d'inonder le journal
            }
            bool estTelemetrie = TraiterTelemetrie(ligne);
            if (!estTelemetrie || chkTelemetrie.Checked) Journal("< " + ligne);
        }

        static bool EstIllisible(string s)
        {
            int bizarres = 0;
            foreach (char c in s)
                if (c == '\uFFFD' || (c < ' ' && c != '\t') || (c > '~' && !char.IsLetter(c))) bizarres++;
            return bizarres * 4 > s.Length;
        }

        // Une ligne qui commence par « { » est une trame JSON : on l'affiche dans le panneau
        // et on s'en sert pour connaître les vraies vitesses du robot.
        bool TraiterTelemetrie(string ligne)
        {
            if (!ligne.StartsWith("{")) return false;
            Dictionary<string, object> d = null;
            try { d = json.DeserializeObject(ligne) as Dictionary<string, object>; } catch { }
            if (d == null)
            {
                telemetrie.Invalides++;     // trame abîmée (perte d'octets sur la liaison) : comptée, pas affichée
                telemetrie.Invalidate();
                return true;
            }

            telemetrie.Trames++;
            telemetrie.DerniereTrame = DateTime.Now;
            telemetrie.Valeurs.Clear();
            telemetrie.EtatRobot = null;
            foreach (var kv in d)
            {
                if (kv.Key == "state" && kv.Value is string) { telemetrie.EtatRobot = (string)kv.Value; continue; }
                telemetrie.Valeurs.Add(new KeyValuePair<string, string>(kv.Key, PanneauTelemetrie.Formater(kv.Key, kv.Value)));
            }
            telemetrie.Invalidate();

            foreach (var r in reglages)
            {
                object v;
                if (r.CleTelemetrie != null && d.TryGetValue(r.CleTelemetrie, out v) &&
                    (v is int || v is long || v is decimal || v is double))
                    SynchroniserVitesse(r, (int)Math.Round(Convert.ToDouble(v)));
            }
            return true;
        }

        void SynchroniserVitesse(ReglageVitesse r, int surRobot)
        {
            if (port == null) return;   // (mode --demo : pas de robot à synchroniser)
            surRobot = Math.Max(VitesseMin, Math.Min(VitesseMax, surRobot));
            if (r.SynchroAttendue)
            {
                // Première trame après la connexion : le curseur prend la vraie valeur du robot.
                r.SynchroAttendue = false;
                r.Attente.Clear();
                r.Envoyee = r.Consigne = surRobot;
                r.Curseur.Afficher(surRobot);
                r.LblValeur.Text = surRobot.ToString();
                Journal(r.Nom + " lue sur le robot : " + surRobot);
                Sauver();
                return;
            }
            // Ensuite, quand rien n'est en cours d'envoi, on vérifie que le robot a bien la valeur prévue
            // (commandes perdues, Arduino redémarré...). Si non, on corrige : le curseur a le dernier mot.
            bool auRepos = r.Attente.Count == 0 && r.Envoyee == r.Consigne &&
                           (DateTime.Now - r.DernierEnvoi).TotalMilliseconds > 2500;   // laisse le robot finir de traiter
            if (auRepos && surRobot != r.Envoyee)
            {
                Journal(r.Nom + " : le robot indique " + surRobot + " au lieu de " + r.Envoyee + ", correction.");
                r.Envoyee = surRobot;
            }
        }

        void Etat(string texte, Color couleur)
        {
            lblEtat.Text = texte;
            lblEtat.ForeColor = couleur;
        }

        void Journal(string texte)
        {
            if (txtJournal == null || txtJournal.IsDisposed) return;
            if (txtJournal.TextLength > 40000)
                txtJournal.Text = txtJournal.Text.Substring(txtJournal.TextLength - 20000);
            txtJournal.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + texte + "\r\n");
        }
    }

    static class Programme
    {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Fenetre());
        }
    }
}

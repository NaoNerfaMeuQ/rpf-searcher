using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using CodeWalker.GameFiles;

namespace RPFSearcher
{
    public class IndexedItem
    {
        public string Name;
        public string NameLower;
        public string FullPath;
        public string FullPathLower;
        public string RootRpfRelPath;
        public string Extension;
        public long Size;
        public RpfEntry Entry;
        public RpfFile RpfFile;
    }

    public class RpfSummary
    {
        public string RelPath;
        public string FullDiskPath;
        public int EntryCount;
        public string Error;
        public string Encryption;

        public override string ToString()
        {
            if (string.IsNullOrEmpty(RelPath))
                return string.Format("★ TODOS OS .RPF ({0:N0} itens)", EntryCount);
            if (!string.IsNullOrEmpty(Error))
                return string.Format("[!] {0} — {1}", RelPath, Error);
            return string.Format("{0}  ({1:N0})", RelPath, EntryCount);
        }
    }

    public class MainForm : Form
    {
        private TextBox txtTarget;
        private Button btnPickFolder;
        private Button btnPickFile;
        private Button btnPickGtaKeys;
        private CheckBox chkGen9;
        private Button btnScan;

        private TextBox txtSearch;
        private ComboBox cmbExt;
        private CheckBox chkSearchFullPath;
        private Label lblStats;

        private SplitContainer split;
        private Label lblRpfHeader;
        private TextBox txtRpfFilter;
        private ListBox lstRpfs;
        private ListView listView;

        private List<RpfSummary> allRpfs = new List<RpfSummary>();
        private List<RpfSummary> visibleRpfs = new List<RpfSummary>();
        private string selectedRpfFilter = ""; // empty = all

        private List<IndexedItem> allItems = new List<IndexedItem>();
        private List<IndexedItem> filteredItems = new List<IndexedItem>();

        private Button btnExtract;
        private Button btnCopyPath;
        private Button btnExportList;
        private Button btnPreview;

        private Label lblStatus;
        private string gtaKeyFolder = "";
        private bool keysLoaded = false;
        private bool isScanning = false;

        private static readonly string ConfigFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.txt");

        public MainForm()
        {
            Text = "RPF Searcher — Leitor e Buscador de .rpf (GTA V / FiveM)";
            Size = new Size(1240, 740);
            MinimumSize = new Size(920, 540);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(24, 24, 28);
            ForeColor = Color.FromArgb(235, 235, 240);
            Font = new Font("Segoe UI", 9.5f);
            AllowDrop = true;
            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;

            BuildUI();
            LoadConfig();
        }

        private void BuildUI()
        {
            var topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 112,
                Padding = new Padding(12, 10, 12, 6),
                BackColor = Color.FromArgb(32, 32, 38)
            };

            // Row 1: Target path + buttons
            var lblTarget = new Label
            {
                Text = "Pasta ou .rpf:",
                Location = new Point(12, 14),
                AutoSize = true,
                ForeColor = Color.FromArgb(180, 185, 195)
            };

            txtTarget = new TextBox
            {
                Location = new Point(106, 11),
                Width = 570,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.FromArgb(44, 44, 52),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            txtTarget.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    StartScan();
                }
            };

            btnPickFile = MakeButton("Abrir .rpf", 684, 10, 90, Color.FromArgb(55, 65, 85));
            btnPickFile.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnPickFile.Click += (s, e) => PickFile();

            btnPickFolder = MakeButton("Abrir Pasta", 780, 10, 95, Color.FromArgb(55, 65, 85));
            btnPickFolder.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnPickFolder.Click += (s, e) => PickFolder();

            btnPickGtaKeys = MakeButton("Chaves GTA", 881, 10, 95, Color.FromArgb(62, 58, 78));
            btnPickGtaKeys.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnPickGtaKeys.Click += (s, e) => PickGtaKeysFolder();

            chkGen9 = new CheckBox
            {
                Text = "Enhanced (Gen9)",
                Location = new Point(984, 13),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                ForeColor = Color.FromArgb(200, 205, 215)
            };
            chkGen9.CheckedChanged += (s, e) => SaveConfig();

            btnScan = MakeButton("Escanear", 1114, 10, 98, Color.FromArgb(46, 125, 210));
            btnScan.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnScan.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnScan.Click += (s, e) => StartScan();

            // Row 2: Search bar + filters
            var lblSearch = new Label
            {
                Text = "Pesquisar:",
                Location = new Point(12, 54),
                AutoSize = true,
                ForeColor = Color.FromArgb(180, 185, 195)
            };

            txtSearch = new TextBox
            {
                Location = new Point(106, 51),
                Width = 570,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.FromArgb(44, 44, 52),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            txtSearch.TextChanged += (s, e) => ApplyFilter();

            var lblTip = new Label
            {
                Text = "Dica: cole o caminho e aperte Enter. Na pesquisa, espaço = E (ex: adder ytd) e | ou , = OU (ex: adder|zentorno). Escaneia todas as subpastas.",
                Location = new Point(106, 82),
                AutoSize = true,
                ForeColor = Color.FromArgb(135, 140, 155),
                Font = new Font("Segoe UI", 8.2f)
            };

            cmbExt = new ComboBox
            {
                Location = new Point(684, 51),
                Width = 115,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(44, 44, 52),
                ForeColor = Color.White
            };
            cmbExt.Items.AddRange(new object[] {
                "Todas ext.", ".ydr", ".ytd", ".yft", ".ymap", ".ytyp", ".ymt", ".meta", ".xml", ".ysc", ".ycd", ".rpf", ".awc", ".dat"
            });
            cmbExt.SelectedIndex = 0;
            cmbExt.SelectedIndexChanged += (s, e) => ApplyFilter();

            chkSearchFullPath = new CheckBox
            {
                Text = "Buscar no caminho todo",
                Location = new Point(808, 53),
                AutoSize = true,
                Checked = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                ForeColor = Color.FromArgb(200, 205, 215)
            };
            chkSearchFullPath.CheckedChanged += (s, e) => ApplyFilter();

            lblStats = new Label
            {
                Text = "0 itens",
                Location = new Point(990, 54),
                Width = 222,
                TextAlign = ContentAlignment.MiddleRight,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                ForeColor = Color.FromArgb(120, 195, 255),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };

            topPanel.Controls.AddRange(new Control[] {
                lblTarget, txtTarget, btnPickFile, btnPickFolder, btnPickGtaKeys, chkGen9, btnScan,
                lblSearch, txtSearch, lblTip, cmbExt, chkSearchFullPath, lblStats
            });

            // Bottom action bar
            var bottomPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                BackColor = Color.FromArgb(32, 32, 38),
                Padding = new Padding(12, 8, 12, 8)
            };

            btnExtract = MakeButton("Extrair Selecionado(s)", 12, 8, 155, Color.FromArgb(46, 138, 87));
            btnExtract.Click += (s, e) => ExtractSelected();

            btnPreview = MakeButton("Ver Texto/XML", 175, 8, 120, Color.FromArgb(55, 65, 85));
            btnPreview.Click += (s, e) => PreviewSelected();

            btnCopyPath = MakeButton("Copiar Caminho(s)", 303, 8, 135, Color.FromArgb(55, 65, 85));
            btnCopyPath.Click += (s, e) => CopySelectedPaths();

            btnExportList = MakeButton("Exportar Lista (.txt)", 446, 8, 140, Color.FromArgb(55, 65, 85));
            btnExportList.Click += (s, e) => ExportFilteredList();

            lblStatus = new Label
            {
                Text = "Pronto. Selecione uma pasta com .rpf (ou arraste aqui) e clique em Escanear.",
                Location = new Point(598, 13),
                Width = 610,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(165, 170, 185)
            };

            bottomPanel.Controls.AddRange(new Control[] {
                btnExtract, btnPreview, btnCopyPath, btnExportList, lblStatus
            });

            // SplitContainer: Left = list of all .rpf files found (root + subfolders), Right = entries inside them
            split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterDistance = 320,
                BackColor = Color.FromArgb(40, 40, 48),
                SplitterWidth = 4
            };

            var leftPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(26, 26, 32)
            };

            lblRpfHeader = new Label
            {
                Text = "Arquivos .rpf encontrados (0)",
                Dock = DockStyle.Top,
                Height = 26,
                Padding = new Padding(8, 5, 8, 0),
                ForeColor = Color.FromArgb(150, 195, 255),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                BackColor = Color.FromArgb(30, 30, 36)
            };

            txtRpfFilter = new TextBox
            {
                Dock = DockStyle.Top,
                BackColor = Color.FromArgb(40, 40, 48),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            txtRpfFilter.TextChanged += (s, e) => RefreshRpfListBox();

            lstRpfs = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(22, 22, 27),
                ForeColor = Color.FromArgb(220, 224, 232),
                BorderStyle = BorderStyle.None,
                IntegralHeight = false,
                HorizontalScrollbar = true
            };
            lstRpfs.SelectedIndexChanged += (s, e) =>
            {
                var sel = lstRpfs.SelectedItem as RpfSummary;
                selectedRpfFilter = (sel != null && !string.IsNullOrEmpty(sel.RelPath)) ? sel.RelPath : "";
                ApplyFilter();
            };

            leftPanel.Controls.Add(lstRpfs);
            leftPanel.Controls.Add(txtRpfFilter);
            leftPanel.Controls.Add(lblRpfHeader);
            split.Panel1.Controls.Add(leftPanel);

            // Virtual ListView for instant rendering even with 500,000+ entries
            listView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = false,
                VirtualMode = true,
                MultiSelect = true,
                BackColor = Color.FromArgb(20, 20, 24),
                ForeColor = Color.FromArgb(230, 230, 235),
                BorderStyle = BorderStyle.None
            };
            listView.Columns.Add("Nome do Arquivo", 240);
            listView.Columns.Add("Ext.", 65);
            listView.Columns.Add("Tamanho", 85, HorizontalAlignment.Right);
            listView.Columns.Add("Arquivo .rpf (subpasta)", 230);
            listView.Columns.Add("Caminho Interno", 420);

            listView.RetrieveVirtualItem += (s, e) =>
            {
                if (e.ItemIndex >= 0 && e.ItemIndex < filteredItems.Count)
                {
                    var it = filteredItems[e.ItemIndex];
                    var lvi = new ListViewItem(it.Name);
                    lvi.SubItems.Add(it.Extension);
                    lvi.SubItems.Add(FormatSize(it.Size));
                    lvi.SubItems.Add(it.RootRpfRelPath);
                    lvi.SubItems.Add(it.FullPath);
                    e.Item = lvi;
                }
                else
                {
                    e.Item = new ListViewItem("");
                }
            };

            listView.DoubleClick += (s, e) => PreviewSelected();

            var ctx = new ContextMenuStrip();
            ctx.Items.Add("Extrair selecionado(s)...", null, (s, e) => ExtractSelected());
            ctx.Items.Add("Visualizar como texto/XML", null, (s, e) => PreviewSelected());
            ctx.Items.Add("Copiar caminho(s)", null, (s, e) => CopySelectedPaths());
            ctx.Items.Add("Copiar nome(s)", null, (s, e) => CopySelectedNames());
            listView.ContextMenuStrip = ctx;

            split.Panel2.Controls.Add(listView);

            Controls.Add(split);
            Controls.Add(topPanel);
            Controls.Add(bottomPanel);
        }

        private void LoadConfig()
        {
            try
            {
                if (!File.Exists(ConfigFile)) return;
                foreach (var line in File.ReadAllLines(ConfigFile))
                {
                    int idx = line.IndexOf('=');
                    if (idx <= 0) continue;
                    string k = line.Substring(0, idx).Trim();
                    string v = line.Substring(idx + 1).Trim();
                    if (k == "GtaKeyFolder" && Directory.Exists(v)) gtaKeyFolder = v;
                    if (k == "Gen9") chkGen9.Checked = (v == "1");
                }
            }
            catch { }
        }

        private void SaveConfig()
        {
            try
            {
                File.WriteAllLines(ConfigFile, new[]
                {
                    "GtaKeyFolder=" + (gtaKeyFolder ?? ""),
                    "Gen9=" + (chkGen9.Checked ? "1" : "0")
                });
            }
            catch { }
        }

        private Button MakeButton(string text, int x, int y, int w, Color bg)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
        }

        private void OnDragDrop(object sender, DragEventArgs e)
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files != null && files.Length > 0)
            {
                txtTarget.Text = files[0];
                StartScan();
            }
        }

        private void PickFile()
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Arquivos RPF (*.rpf)|*.rpf|Todos os arquivos (*.*)|*.*";
                ofd.Title = "Selecione um arquivo .rpf";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    txtTarget.Text = ofd.FileName;
                    StartScan();
                }
            }
        }

        private void PickFolder()
        {
            using (var fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Selecione a pasta contendo arquivos .rpf (inclui todas as subpastas automaticamente)";
                if (!string.IsNullOrEmpty(txtTarget.Text) && Directory.Exists(txtTarget.Text))
                    fbd.SelectedPath = txtTarget.Text;
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    txtTarget.Text = fbd.SelectedPath;
                    StartScan();
                }
            }
        }

        private void PickGtaKeysFolder()
        {
            using (var fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Selecione a pasta de instalação do GTA V (onde está GTA5.exe ou GTA5_Enhanced.exe) para descriptografar RPFs oficiais";
                if (!string.IsNullOrEmpty(gtaKeyFolder) && Directory.Exists(gtaKeyFolder))
                    fbd.SelectedPath = gtaKeyFolder;
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    gtaKeyFolder = fbd.SelectedPath;
                    if (File.Exists(Path.Combine(gtaKeyFolder, "GTA5_Enhanced.exe")))
                        chkGen9.Checked = true;
                    keysLoaded = false;
                    SaveConfig();
                    SetStatus("Pasta de chaves GTA salva: " + gtaKeyFolder);
                    if (!string.IsNullOrEmpty(txtTarget.Text))
                        StartScan();
                }
            }
        }

        private void SetStatus(string msg)
        {
            if (InvokeRequired)
                BeginInvoke(new Action(() => lblStatus.Text = msg));
            else
                lblStatus.Text = msg;
        }

        private static List<string> EnumerateRpfFilesSafe(string rootDir)
        {
            var found = new List<string>();
            var stack = new Stack<string>();
            stack.Push(rootDir);

            while (stack.Count > 0)
            {
                string dir = stack.Pop();
                try
                {
                    foreach (var file in Directory.GetFiles(dir, "*.rpf"))
                    {
                        found.Add(file);
                    }
                }
                catch { }

                try
                {
                    foreach (var sub in Directory.GetDirectories(dir))
                    {
                        stack.Push(sub);
                    }
                }
                catch { }
            }
            return found;
        }

        private static string FindGtaRootWalkingUp(string startPath, out bool detectedGen9)
        {
            detectedGen9 = false;
            try
            {
                string dir = Directory.Exists(startPath) ? startPath : Path.GetDirectoryName(startPath);
                while (!string.IsNullOrEmpty(dir))
                {
                    if (File.Exists(Path.Combine(dir, "GTA5_Enhanced.exe")))
                    {
                        detectedGen9 = true;
                        return dir;
                    }
                    if (File.Exists(Path.Combine(dir, "GTA5.exe")))
                    {
                        detectedGen9 = false;
                        return dir;
                    }
                    var parent = Directory.GetParent(dir);
                    dir = parent != null ? parent.FullName : null;
                }
            }
            catch { }
            return null;
        }

        private static void InspectRpfHeader(string path, out string magic, out string encLabel, out bool needsGtaKeys)
        {
            magic = "???";
            encLabel = "???";
            needsGtaKeys = false;
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var br = new BinaryReader(fs))
                {
                    if (fs.Length < 16) return;
                    byte[] m = br.ReadBytes(4);
                    // RPF7 is stored as 0x52504637 (little-endian bytes: 37 46 50 52 = "7FPR") or ASCII "RPF7"
                    uint mVal = BitConverter.ToUInt32(m, 0);
                    if (mVal == 0x52504637) magic = "RPF7";
                    else if (mVal == 0x52504638) magic = "RPF8";
                    else if (mVal == 0x52504636) magic = "RPF6";
                    else if (mVal == 0x52504634) magic = "RPF4";
                    else if (mVal == 0x52504633) magic = "RPF3";
                    else if (mVal == 0x52504632) magic = "RPF2";
                    else magic = Encoding.ASCII.GetString(m);

                    br.ReadUInt32(); // entryCount
                    br.ReadUInt32(); // namesLength
                    uint enc = br.ReadUInt32();

                    if (enc == 0x4E45504F) { encLabel = "OPEN"; needsGtaKeys = false; }
                    else if (enc == 0x00000000) { encLabel = "NONE"; needsGtaKeys = false; }
                    else if (enc == 0x0FFFFFF9) { encLabel = "AES"; needsGtaKeys = true; }
                    else if (enc == 0x0FEFFFFF) { encLabel = "NG"; needsGtaKeys = true; }
                    else { encLabel = "0x" + enc.ToString("X8"); }
                }
            }
            catch { }
        }

        private async void StartScan()
        {
            if (isScanning) return;
            string target = txtTarget.Text.Trim().Trim('"');
            if (string.IsNullOrEmpty(target) || (!File.Exists(target) && !Directory.Exists(target)))
            {
                MessageBox.Show("Selecione um arquivo .rpf ou uma pasta válida.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            isScanning = true;
            btnScan.Enabled = false;
            allItems.Clear();
            filteredItems.Clear();
            allRpfs.Clear();
            selectedRpfFilter = "";
            listView.VirtualListSize = 0;
            lstRpfs.Items.Clear();
            lblStats.Text = "Escaneando...";
            SetStatus("Procurando arquivos .rpf na pasta e subpastas...");

            bool gen9 = chkGen9.Checked;
            int encryptedFailedCount = 0;

            await Task.Run(() =>
            {
                try
                {
                    // Auto-detect GTA folder walking up parent directories
                    string keyDir = gtaKeyFolder;
                    bool detectedGen9 = false;
                    string autoDir = FindGtaRootWalkingUp(target, out detectedGen9);
                    if (!string.IsNullOrEmpty(autoDir))
                    {
                        keyDir = autoDir;
                        gen9 = detectedGen9;
                        BeginInvoke(new Action(() => chkGen9.Checked = gen9));
                    }

                    if (!string.IsNullOrEmpty(keyDir) && (!keysLoaded || GTA5Keys.PC_AES_KEY == null))
                    {
                        SetStatus("Carregando chaves do GTA V de: " + keyDir);
                        try
                        {
                            GTA5Keys.LoadFromPath(keyDir, gen9, null);
                            keysLoaded = (GTA5Keys.PC_AES_KEY != null);
                        }
                        catch { }
                    }

                    var rpfPaths = new List<string>();
                    if (File.Exists(target))
                    {
                        rpfPaths.Add(target);
                    }
                    else
                    {
                        rpfPaths = EnumerateRpfFilesSafe(target);
                    }

                    int rpfCount = 0;
                    int totalRpfs = rpfPaths.Count;
                    var results = new List<IndexedItem>(10000);
                    var rpfSummaries = new List<RpfSummary>();

                    foreach (var rpfPath in rpfPaths)
                    {
                        rpfCount++;
                        string rel = File.Exists(target)
                            ? Path.GetFileName(rpfPath)
                            : rpfPath.Substring(target.Length).TrimStart('\\', '/');
                        SetStatus(string.Format("Lendo ({0}/{1}): {2}", rpfCount, totalRpfs, rel));

                        int beforeCount = results.Count;
                        string errMsg = null;
                        string magic, encName;
                        bool needsKeys;
                        InspectRpfHeader(rpfPath, out magic, out encName, out needsKeys);

                        if (magic != "RPF7")
                        {
                            errMsg = string.Format("Formato {0} (não é RPF7)", magic);
                        }
                        else if (needsKeys && GTA5Keys.PC_AES_KEY == null)
                        {
                            errMsg = string.Format("RPF7 criptografado ({0}) — clique em 'Chaves GTA'", encName);
                            encryptedFailedCount++;
                        }
                        else
                        {
                            try
                            {
                                var rpf = new RpfFile(rpfPath, rel);
                                var errors = new List<string>();
                                rpf.ScanStructure(null, (e) => { if (!string.IsNullOrEmpty(e)) errors.Add(e); });

                                CollectEntries(rpf, rel, results);

                                if (results.Count == beforeCount)
                                {
                                    if (!string.IsNullOrEmpty(rpf.LastError))
                                        errMsg = rpf.LastError.Split('\n')[0].Trim();
                                    else if (errors.Count > 0)
                                        errMsg = errors[0].Split('\n')[0].Trim();
                                }
                            }
                            catch (Exception ex)
                            {
                                errMsg = ex.Message;
                            }
                        }

                        rpfSummaries.Add(new RpfSummary
                        {
                            RelPath = rel,
                            FullDiskPath = rpfPath,
                            EntryCount = results.Count - beforeCount,
                            Error = errMsg,
                            Encryption = encName
                        });
                    }

                    rpfSummaries.Insert(0, new RpfSummary
                    {
                        RelPath = "",
                        EntryCount = results.Count
                    });

                    allItems = results;
                    allRpfs = rpfSummaries;
                }
                catch (Exception ex)
                {
                    SetStatus("Erro: " + ex.Message);
                }
            });

            isScanning = false;
            btnScan.Enabled = true;

            int totalRpfFiles = Math.Max(0, allRpfs.Count - 1);
            lblRpfHeader.Text = string.Format("Arquivos .rpf encontrados ({0:N0})", totalRpfFiles);
            RefreshRpfListBox();
            ApplyFilter();

            if (totalRpfFiles == 0)
            {
                SetStatus("Nenhum arquivo .rpf encontrado nessa pasta ou subpastas.");
            }
            else if (allItems.Count == 0 && encryptedFailedCount > 0)
            {
                SetStatus(string.Format("{0} .rpf encontrados, mas usam criptografia RPF7 (NG/AES). Aponte 'Chaves GTA' ou veja o formato à esquerda.", totalRpfFiles));
            }
            else
            {
                SetStatus(string.Format("Concluído! {0:N0} .rpf encontrados | {1:N0} arquivos indexados.", totalRpfFiles, allItems.Count));
            }
        }

        private void RefreshRpfListBox()
        {
            string f = (txtRpfFilter.Text ?? "").Trim().ToLowerInvariant();
            lstRpfs.BeginUpdate();
            lstRpfs.Items.Clear();
            visibleRpfs.Clear();

            foreach (var r in allRpfs)
            {
                if (string.IsNullOrEmpty(r.RelPath) || string.IsNullOrEmpty(f) || r.RelPath.ToLowerInvariant().Contains(f))
                {
                    visibleRpfs.Add(r);
                    lstRpfs.Items.Add(r);
                }
            }
            if (lstRpfs.Items.Count > 0)
                lstRpfs.SelectedIndex = 0;
            lstRpfs.EndUpdate();
        }

        private void CollectEntries(RpfFile rpf, string rootRpfRelPath, List<IndexedItem> results)
        {
            if (rpf == null) return;

            if (rpf.AllEntries != null)
            {
                foreach (var entry in rpf.AllEntries)
                {
                    if (entry == null || entry is RpfDirectoryEntry) continue;

                    long size = 0;
                    var fe = entry as RpfFileEntry;
                    if (fe != null) size = fe.GetFileSize();

                    string name = entry.Name ?? "";
                    string path = entry.Path ?? name;
                    string ext = Path.GetExtension(name).ToLowerInvariant();

                    results.Add(new IndexedItem
                    {
                        Name = name,
                        NameLower = name.ToLowerInvariant(),
                        FullPath = path,
                        FullPathLower = (rootRpfRelPath + "\\" + path).ToLowerInvariant(),
                        RootRpfRelPath = rootRpfRelPath,
                        Extension = ext,
                        Size = size,
                        Entry = entry,
                        RpfFile = rpf
                    });
                }
            }

            if (rpf.Children != null)
            {
                foreach (var child in rpf.Children)
                {
                    CollectEntries(child, rootRpfRelPath, results);
                }
            }
        }

        private void ApplyFilter()
        {
            string query = (txtSearch.Text ?? "").Trim().ToLowerInvariant();
            string extFilter = cmbExt.SelectedIndex > 0 ? cmbExt.SelectedItem.ToString().ToLowerInvariant() : "";
            bool fullPath = chkSearchFullPath.Checked;

            IEnumerable<IndexedItem> seq = allItems;

            if (!string.IsNullOrEmpty(selectedRpfFilter))
            {
                seq = seq.Where(x => x.RootRpfRelPath == selectedRpfFilter);
            }

            if (!string.IsNullOrEmpty(extFilter))
            {
                seq = seq.Where(x => x.Extension == extFilter);
            }

            if (!string.IsNullOrEmpty(query))
            {
                var orGroups = query.Split(new[] { '|', ',' }, StringSplitOptions.RemoveEmptyEntries)
                                    .Select(g => g.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                                    .Where(terms => terms.Length > 0)
                                    .ToArray();

                if (orGroups.Length > 0)
                {
                    seq = seq.Where(item =>
                    {
                        string hay = fullPath ? item.FullPathLower : item.NameLower;
                        foreach (var andTerms in orGroups)
                        {
                            bool allMatch = true;
                            foreach (var term in andTerms)
                            {
                                if (!hay.Contains(term))
                                {
                                    allMatch = false;
                                    break;
                                }
                            }
                            if (allMatch) return true;
                        }
                        return false;
                    });
                }
            }

            filteredItems = seq.ToList();
            listView.VirtualListSize = filteredItems.Count;
            listView.Invalidate();
            lblStats.Text = string.Format("{0:N0} / {1:N0} itens", filteredItems.Count, allItems.Count);
        }

        private List<IndexedItem> GetSelectedItems()
        {
            var list = new List<IndexedItem>();
            foreach (int idx in listView.SelectedIndices)
            {
                if (idx >= 0 && idx < filteredItems.Count)
                    list.Add(filteredItems[idx]);
            }
            return list;
        }

        private void ExtractSelected()
        {
            var selected = GetSelectedItems();
            if (selected.Count == 0)
            {
                MessageBox.Show("Selecione pelo menos um arquivo na lista.", "Extrair", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Escolha a pasta de destino para extrair os arquivos selecionados";
                if (fbd.ShowDialog() != DialogResult.OK) return;

                int ok = 0, fail = 0;
                foreach (var item in selected)
                {
                    try
                    {
                        var fe = item.Entry as RpfFileEntry;
                        if (fe == null) continue;
                        byte[] data = item.RpfFile.ExtractFile(fe);
                        if (data != null)
                        {
                            string outPath = Path.Combine(fbd.SelectedPath, item.Name);
                            File.WriteAllBytes(outPath, data);
                            ok++;
                        }
                        else fail++;
                    }
                    catch { fail++; }
                }

                SetStatus(string.Format("Extraídos: {0} | Falhas: {1}", ok, fail));
                MessageBox.Show(string.Format("Extração concluída!\nSucesso: {0}\nFalhas: {1}", ok, fail), "Extrair", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void PreviewSelected()
        {
            var selected = GetSelectedItems();
            if (selected.Count == 0) return;

            var item = selected[0];
            var fe = item.Entry as RpfFileEntry;
            if (fe == null) return;

            try
            {
                byte[] data = item.RpfFile.ExtractFile(fe);
                if (data == null)
                {
                    MessageBox.Show("Não foi possível ler este arquivo (pode estar criptografado — selecione a pasta do GTA V em 'Chaves GTA').", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int maxBytes = Math.Min(data.Length, 256 * 1024);
                string text = Encoding.UTF8.GetString(data, 0, maxBytes);

                var dlg = new Form
                {
                    Text = "Pré-visualização — " + item.FullPath,
                    Size = new Size(860, 580),
                    StartPosition = FormStartPosition.CenterParent,
                    BackColor = Color.FromArgb(24, 24, 28),
                    ForeColor = Color.White
                };
                var box = new TextBox
                {
                    Dock = DockStyle.Fill,
                    Multiline = true,
                    ScrollBars = ScrollBars.Both,
                    ReadOnly = true,
                    WordWrap = false,
                    Font = new Font("Consolas", 9.5f),
                    BackColor = Color.FromArgb(20, 20, 24),
                    ForeColor = Color.FromArgb(220, 230, 240),
                    Text = text
                };
                dlg.Controls.Add(box);
                dlg.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao ler arquivo: " + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CopySelectedPaths()
        {
            var selected = GetSelectedItems();
            if (selected.Count == 0) return;
            Clipboard.SetText(string.Join(Environment.NewLine, selected.Select(x => x.RootRpfRelPath + " -> " + x.FullPath)));
            SetStatus(string.Format("{0} caminho(s) copiado(s)!", selected.Count));
        }

        private void CopySelectedNames()
        {
            var selected = GetSelectedItems();
            if (selected.Count == 0) return;
            Clipboard.SetText(string.Join(Environment.NewLine, selected.Select(x => x.Name)));
            SetStatus(string.Format("{0} nome(s) copiado(s)!", selected.Count));
        }

        private void ExportFilteredList()
        {
            if (filteredItems.Count == 0) return;
            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "Arquivo de texto (*.txt)|*.txt|CSV (*.csv)|*.csv";
                sfd.FileName = "resultados_rpf.txt";
                if (sfd.ShowDialog() != DialogResult.OK) return;

                bool csv = sfd.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);
                using (var sw = new StreamWriter(sfd.FileName, false, Encoding.UTF8))
                {
                    if (csv) sw.WriteLine("Nome,Extensao,Tamanho,RPF,Caminho");
                    foreach (var it in filteredItems)
                    {
                        if (csv)
                            sw.WriteLine("\"{0}\",\"{1}\",{2},\"{3}\",\"{4}\"", it.Name, it.Extension, it.Size, it.RootRpfRelPath, it.FullPath);
                        else
                            sw.WriteLine(it.RootRpfRelPath + " -> " + it.FullPath);
                    }
                }
                SetStatus("Lista exportada para: " + sfd.FileName);
            }
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.0") + " KB";
            return (bytes / (1024.0 * 1024.0)).ToString("0.00") + " MB";
        }

        [STAThread]
        public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var form = new MainForm();
            if (args != null && args.Length > 0 && (File.Exists(args[0]) || Directory.Exists(args[0])))
            {
                form.txtTarget.Text = args[0];
                form.Shown += (s, e) => form.StartScan();
            }
            Application.Run(form);
        }
    }
}

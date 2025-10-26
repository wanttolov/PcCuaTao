using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using LibreHardwareMonitor.Hardware;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace PCCuaTao
{
    public partial class Form1 : Form
    {
        private Computer computer;
        private System.Windows.Forms.Timer updateTimer;
        private Button stressCpuBtn;
        private Button screenshotBtn;
        private bool isStressing = false;
        private Process stressProcess;
        private float maxCpuTemp = 0f;
        private int cpuCores = 0;
        private int cpuThreads = 0;

        private Panel mainPanel;
        private Dictionary<string, Label> allLabels = new Dictionary<string, Label>();
        private int memorySlotCount = 0;

        public Form1()
        {
            InitializeComponent();

            this.AutoScaleMode = AutoScaleMode.None;
            this.Font = new Font("Segoe UI", 15F, FontStyle.Regular, GraphicsUnit.Pixel);

            this.SetStyle(ControlStyles.OptimizedDoubleBuffer |
                          ControlStyles.AllPaintingInWmPaint |
                          ControlStyles.UserPaint, true);

            GetCpuCoreThreadInfo();
            CountMemorySlots();
            InitializeHardwareMonitor();
            SetupUI();
            CreateStaticLabels();
            UpdateHardwareDisplay();
            FinalizeWindowSize();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            base.OnPaint(e);
        }

        private void GetCpuCoreThreadInfo()
        {
            try
            {
                var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_Processor");
                foreach (System.Management.ManagementObject obj in searcher.Get())
                {
                    cpuCores = Convert.ToInt32(obj["NumberOfCores"]);
                    cpuThreads = Convert.ToInt32(obj["NumberOfLogicalProcessors"]);
                    break;
                }
            }
            catch { }
        }

        private void CountMemorySlots()
        {
            try
            {
                var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemory");
                memorySlotCount = 0;
                foreach (System.Management.ManagementObject obj in searcher.Get())
                {
                    memorySlotCount++;
                }
            }
            catch { }
        }

        private void InitializeHardwareMonitor()
        {
            computer = new Computer
            {
                IsCpuEnabled = true,
                IsGpuEnabled = true,
                IsMemoryEnabled = true,
                IsMotherboardEnabled = true,
                IsStorageEnabled = true
            };

            computer.Open();
            computer.Accept(new UpdateVisitor());

            updateTimer = new System.Windows.Forms.Timer();
            updateTimer.Interval = 2000;
            updateTimer.Tick += (s, e) => UpdateHardwareDisplay();
            updateTimer.Start();
        }

        private void SetupUI()
        {
            this.Text = "PC CỦA TAO - Hardware Monitor";
            this.BackColor = Color.FromArgb(30, 30, 30);
            this.ClientSize = new Size(650, 400);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;

            Label titleLabel = new Label
            {
                Text = "PC CỦA TAO",
                Font = new Font("Segoe UI", 27, FontStyle.Bold, GraphicsUnit.Pixel),
                ForeColor = Color.FromArgb(100, 220, 200),
                Location = new Point(20, 15),
                AutoSize = true
            };
            this.Controls.Add(titleLabel);

            stressCpuBtn = new Button
            {
                Text = "⚡ Stress CPU",
                Location = new Point(360, 20),
                Size = new Size(135, 35),
                BackColor = Color.FromArgb(210, 140, 100),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel),
                Cursor = Cursors.Hand
            };
            stressCpuBtn.Click += StressCpuBtn_Click;
            this.Controls.Add(stressCpuBtn);

            screenshotBtn = new Button
            {
                Text = "📷 Chụp ảnh",
                Location = new Point(505, 20),
                Size = new Size(135, 35),
                BackColor = Color.FromArgb(30, 130, 220),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel),
                Cursor = Cursors.Hand
            };
            screenshotBtn.Click += ScreenshotBtn_Click;
            this.Controls.Add(screenshotBtn);

            mainPanel = new Panel
            {
                Location = new Point(20, 75),
                BackColor = Color.FromArgb(40, 40, 40),
                AutoScroll = false
            };
            this.Controls.Add(mainPanel);
        }

        private void CreateStaticLabels()
        {
            int yPos = 15;
            int rowHeight = 39;

            CreateSectionLabel("▸ PROCESSOR", yPos);
            yPos += 35;
            CreateLabelRow("CPU:", "cpu_label", "cpu_value", yPos);
            yPos += rowHeight;

            yPos += 5;
            CreateSectionLabel("▸ MAINBOARD", yPos);
            yPos += 35;
            CreateLabelRow("Board:", "board_label", "board_value", yPos);
            yPos += rowHeight;

            yPos += 5;
            CreateSectionLabel("▸ MEMORY : 64GB", yPos, "memory_header");
            yPos += 35;
            for (int i = 0; i < memorySlotCount; i++)
            {
                CreateLabelRow($"Slot {i + 1}:", $"mem{i + 1}_label", $"mem{i + 1}_value", yPos);
                yPos += rowHeight;
            }

            yPos += 5;
            CreateSectionLabel("▸ GRAPHICS", yPos);
            yPos += 35;

            int gpuCount = computer.Hardware.Count(h =>
                h.HardwareType == HardwareType.GpuNvidia ||
                h.HardwareType == HardwareType.GpuAmd ||
                h.HardwareType == HardwareType.GpuIntel);

            for (int i = 0; i < gpuCount; i++)
            {
                CreateLabelRow($"GPU {i + 1}:", $"gpu{i}_label", $"gpu{i}_value", yPos);
                yPos += rowHeight;
            }

            yPos += 5;
            CreateSectionLabel("▸ STORAGE", yPos);
            yPos += 35;

            int driveCount = computer.Hardware.Count(h => h.HardwareType == HardwareType.Storage);
            for (int i = 0; i < driveCount; i++)
            {
                CreateLabelRow($"Drive {i + 1}:", $"drive{i}_label", $"drive{i}_value", yPos);
                yPos += rowHeight;
            }

            mainPanel.Height = yPos + 20;
        }

        private void CreateSectionLabel(string text, int yPos, string key = null)
        {
            Label label = new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel),
                ForeColor = Color.FromArgb(100, 220, 200),
                Location = new Point(15, yPos),
                AutoSize = true
            };
            mainPanel.Controls.Add(label);
            if (key != null) allLabels[key] = label;
        }

        private void CreateLabelRow(string labelText, string labelKey, string valueKey, int yPos)
        {
            Label nameLabel = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 15, GraphicsUnit.Pixel),
                ForeColor = Color.Gray,
                Location = new Point(35, yPos),
                Size = new Size(70, 20),
                AutoSize = false
            };
            mainPanel.Controls.Add(nameLabel);

            Label valueLabel = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 15, GraphicsUnit.Pixel),
                ForeColor = Color.White,
                Location = new Point(110, yPos),
                AutoSize = true,
                MaximumSize = new Size(0, 20)
            };
            mainPanel.Controls.Add(valueLabel);
            allLabels[valueKey] = valueLabel;

            Label tempLabel = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 15, GraphicsUnit.Pixel),
                ForeColor = Color.White,
                Location = new Point(0, yPos),
                AutoSize = true
            };
            mainPanel.Controls.Add(tempLabel);
            allLabels[valueKey + "_temp"] = tempLabel;
        }

        private float? GetCpuTemperature(IHardware cpu)
        {
            string[] sensorPriority = { "CPU Package", "Package", "Core (Tctl/Tdie)", "Core Average", "CPU", "CPU1", "CPU2", "Core Max", "Core #1", "Core 1" };
            foreach (string sensorName in sensorPriority)
            {
                var sensor = cpu.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Temperature && s.Name.Contains(sensorName) && s.Value.HasValue);
                if (sensor != null && sensor.Value.HasValue) return sensor.Value;
            }
            return cpu.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Temperature && s.Value.HasValue)?.Value;
        }

        private void UpdateHardwareDisplay()
        {
            foreach (var hardware in computer.Hardware) hardware.Update();

            int maxRightPosition = 0;

            var cpu = computer.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Cpu);
            if (cpu != null && allLabels.ContainsKey("cpu_value"))
            {
                float? temp = GetCpuTemperature(cpu);
                float? speed = cpu.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Clock && s.Name.Contains("Core #1"))?.Value;

                if (isStressing && temp.HasValue && temp.Value > maxCpuTemp) maxCpuTemp = temp.Value;

                string speedStr = speed.HasValue ? $" @ {speed.Value:F0}MHz" : "";
                string tempStr = temp.HasValue ? $"{temp.Value:F0}°C" : "";

                Color tempColor = temp.HasValue ? (temp.Value > 80 ? Color.Red : (temp.Value > 70 ? Color.Orange : Color.FromArgb(100, 220, 100))) : Color.White;

                allLabels["cpu_value"].Text = $"{cpu.Name} ({cpuCores}C/{cpuThreads}T){speedStr}";
                allLabels["cpu_value"].ForeColor = Color.White;

                allLabels["cpu_value_temp"].Text = " - " + tempStr;
                allLabels["cpu_value_temp"].Location = new Point(allLabels["cpu_value"].Right + 5, allLabels["cpu_value"].Top);
                allLabels["cpu_value_temp"].ForeColor = tempColor;

                maxRightPosition = Math.Max(maxRightPosition, allLabels["cpu_value_temp"].Right);
            }

            var board = computer.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Motherboard);
            if (board != null && allLabels.ContainsKey("board_value"))
            {
                string biosVersion = "";
                try { biosVersion = " - BIOS: " + new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_BIOS").Get().OfType<System.Management.ManagementObject>().First()["SMBIOSBIOSVersion"]?.ToString(); } catch { }
                allLabels["board_value"].Text = $"{board.Name}{biosVersion}";
                allLabels["board_value"].ForeColor = Color.White;
                maxRightPosition = Math.Max(maxRightPosition, allLabels["board_value"].Right);
            }

            try
            {
                var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemory");
                ulong totalMemory = 0;
                int slotIndex = 0;
                foreach (System.Management.ManagementObject obj in searcher.Get())
                {
                    ulong capacity = Convert.ToUInt64(obj["Capacity"]);
                    totalMemory += capacity;

                    string key = $"mem{slotIndex + 1}_value";
                    if (allLabels.ContainsKey(key))
                    {
                        allLabels[key].Text = $"{obj["Manufacturer"]?.ToString().Trim()} DDR4 {capacity / 1024 / 1024 / 1024}GB {obj["Speed"]}MHz - {obj["PartNumber"]?.ToString().Trim()}";
                        allLabels[key].ForeColor = Color.White;
                        maxRightPosition = Math.Max(maxRightPosition, allLabels[key].Right);
                    }
                    slotIndex++;
                }
                if (allLabels.ContainsKey("memory_header"))
                {
                    allLabels["memory_header"].Text = $"▸ MEMORY : {totalMemory / 1024 / 1024 / 1024}GB";
                }
            }
            catch { }

            int gpuIdx = 0;
            foreach (var gpu in computer.Hardware.Where(h =>
                h.HardwareType == HardwareType.GpuNvidia ||
                h.HardwareType == HardwareType.GpuAmd ||
                h.HardwareType == HardwareType.GpuIntel))
            {
                string key = $"gpu{gpuIdx}_value";
                if (allLabels.ContainsKey(key))
                {
                    float? temp = gpu.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Temperature)?.Value;
                    float? vram = gpu.Sensors.FirstOrDefault(s => s.SensorType == SensorType.SmallData && s.Name.Contains("Memory Total"))?.Value;

                    string vramStr = vram.HasValue ? $" {vram.Value:F0}GB" : "";
                    string tempStr = temp.HasValue ? $"{temp.Value:F0}°C" : "";
                    Color tempColor = temp.HasValue ? (temp.Value > 80 ? Color.Red : (temp.Value > 70 ? Color.Orange : Color.FromArgb(100, 220, 100))) : Color.White;

                    allLabels[key].Text = $"{gpu.Name}{vramStr}";
                    allLabels[key].ForeColor = Color.White;

                    allLabels[key + "_temp"].Text = " - " + tempStr;
                    allLabels[key + "_temp"].Location = new Point(allLabels[key].Right + 5, allLabels[key].Top);
                    allLabels[key + "_temp"].ForeColor = tempColor;

                    maxRightPosition = Math.Max(maxRightPosition, allLabels[key + "_temp"].Right);
                }
                gpuIdx++;
            }

            int driveIdx = 0;
            foreach (var drive in computer.Hardware.Where(h => h.HardwareType == HardwareType.Storage))
            {
                string key = $"drive{driveIdx}_value";
                if (allLabels.ContainsKey(key))
                {
                    float? temp = drive.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Temperature)?.Value;

                    float? capacity = null;
                    try
                    {
                        var diskSearcher = new System.Management.ManagementObjectSearcher($"SELECT * FROM Win32_DiskDrive WHERE Index={driveIdx}");
                        foreach (System.Management.ManagementObject disk in diskSearcher.Get())
                        {
                            ulong size = Convert.ToUInt64(disk["Size"]);
                            capacity = size / 1024f / 1024f / 1024f;
                            break;
                        }
                    }
                    catch { }

                    string capacityStr = capacity.HasValue ? $" {capacity.Value:F0}GB" : "";
                    string tempStr = temp.HasValue ? $"{temp.Value:F0}°C" : "";
                    Color tempColor = temp.HasValue ? (temp.Value > 60 ? Color.Red : (temp.Value > 50 ? Color.Orange : Color.FromArgb(100, 220, 100))) : Color.White;

                    allLabels[key].Text = $"{drive.Name}{capacityStr}";
                    allLabels[key].ForeColor = Color.White;

                    allLabels[key + "_temp"].Text = " - " + tempStr;
                    allLabels[key + "_temp"].Location = new Point(allLabels[key].Right + 5, allLabels[key].Top);
                    allLabels[key + "_temp"].ForeColor = tempColor;

                    maxRightPosition = Math.Max(maxRightPosition, allLabels[key + "_temp"].Right);
                }
                driveIdx++;
            }

            if (maxRightPosition > 0)
            {
                int requiredPanelWidth = maxRightPosition + 40;
                if (requiredPanelWidth > mainPanel.Width)
                {
                    mainPanel.Width = requiredPanelWidth;
                    stressCpuBtn.Location = new Point(mainPanel.Width - 275, 20);
                    screenshotBtn.Location = new Point(mainPanel.Width - 135, 20);
                    this.ClientSize = new Size(mainPanel.Width + 40, this.ClientSize.Height);
                }
            }
        }

        private void FinalizeWindowSize()
        {
            int footerY = mainPanel.Bottom + 15;

            LinkLabel footerLabel = new LinkLabel
            {
                Text = "Copyright © PCX.VN 2025 - PC Cua Tao",
                Font = new Font("Segoe UI", 15, GraphicsUnit.Pixel),
                ForeColor = Color.Gray,
                LinkColor = Color.Gray,
                ActiveLinkColor = Color.LightGray,
                VisitedLinkColor = Color.Gray,
                Location = new Point(20, footerY),
                AutoSize = true,
                Cursor = Cursors.Hand
            };

            footerLabel.LinkArea = new LinkArea(12, 6);

            footerLabel.LinkClicked += (s, e) =>
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "https://pcx.vn",
                        UseShellExecute = true
                    });
                }
                catch { }
            };

            this.Controls.Add(footerLabel);
            this.ClientSize = new Size(this.ClientSize.Width, footerY + 35);
        }

        private async void StressCpuBtn_Click(object sender, EventArgs e)
        {
            if (isStressing)
            {
                // STOP stress test
                isStressing = false;
                await Task.Delay(500); // Wait for threads to finish

                stressCpuBtn.Text = "⚡ Stress CPU";
                stressCpuBtn.BackColor = Color.FromArgb(210, 140, 100);

                MessageBox.Show($"Stress test stopped!\nMax CPU Temperature: {maxCpuTemp:F0}°C", "Test Stopped", MessageBoxButtons.OK, MessageBoxIcon.Information);
                maxCpuTemp = 0f;
                return;
            }

            // START stress test
            isStressing = true;
            maxCpuTemp = 0f;
            stressCpuBtn.Text = "🛑 Dừng";
            stressCpuBtn.BackColor = Color.Red;

            // Start stress threads in background
            await Task.Run(() =>
            {
                int threadCount = Environment.ProcessorCount - 1; // Leave 1 core free
                if (threadCount < 1) threadCount = 1;

                List<Thread> threads = new List<Thread>();

                for (int i = 0; i < threadCount; i++)
                {
                    long startNumber = i * 5000000L;
                    Thread thread = new Thread(() =>
                    {
                        long currentNumber = startNumber;

                        while (isStressing)
                        {
                            // Moderate prime calculation
                            for (long n = currentNumber; n < currentNumber + 5000; n++)
                            {
                                if (!isStressing) break;

                                if (n <= 1) continue;
                                if (n == 2) continue;
                                if (n % 2 == 0) continue;

                                long limit = (long)Math.Sqrt(n);
                                bool isPrime = true;
                                for (long j = 3; j <= limit && isPrime; j += 2)
                                {
                                    if (n % j == 0) isPrime = false;
                                }
                            }
                            currentNumber += 5000;
                        }
                    });
                    thread.IsBackground = true;
                    thread.Priority = ThreadPriority.Normal;
                    thread.Start();
                    threads.Add(thread);
                }
            });
        }

        private void ScreenshotBtn_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Filter = "JPEG Image|*.jpg|PNG Image|*.png",
                Title = "Save Screenshot",
                FileName = $"PC_Cua_Tao_{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                string filePath = saveDialog.FileName;

                this.Activate();
                this.BringToFront();
                Application.DoEvents();
                System.Threading.Thread.Sleep(300);

                using (Bitmap bmp = new Bitmap(this.ClientSize.Width, this.ClientSize.Height))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.CompositingQuality = CompositingQuality.HighQuality;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                        g.CopyFromScreen(
                            this.PointToScreen(new Point(0, 0)),
                            new Point(0, 0),
                            this.ClientSize
                        );
                    }

                    bmp.Save(
                        filePath,
                        filePath.EndsWith(".png") ?
                            System.Drawing.Imaging.ImageFormat.Png :
                            System.Drawing.Imaging.ImageFormat.Jpeg
                    );
                }

                MessageBox.Show(
                    $"Screenshot saved: {filePath}",
                    "Success",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            updateTimer?.Stop();
            isStressing = false;

            try
            {
                if (stressProcess != null && !stressProcess.HasExited)
                {
                    stressProcess.Kill();
                }
            }
            catch { }

            computer?.Close();
            base.OnFormClosing(e);
        }
    }

    class UpdateVisitor : IVisitor
    {
        public void VisitComputer(IComputer computer) { computer.Traverse(this); }
        public void VisitHardware(IHardware hardware) { hardware.Update(); foreach (IHardware subHardware in hardware.SubHardware) subHardware.Accept(this); }
        public void VisitSensor(ISensor sensor) { }
        public void VisitParameter(IParameter parameter) { }
    }
}

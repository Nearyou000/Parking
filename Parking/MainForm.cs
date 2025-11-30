using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Parking
{
    public partial class MainForm : Form
    {
        private DatabaseHelper dbHelper;
        private DataGridView dgvParkingSpots;
        private Button btnLoadSpots;
        private Button btnOpenParkingForm;

        public MainForm()
        {
            InitializeMyComponents();
            dbHelper = new DatabaseHelper();
            LoadParkingSpots();
        }

        private void InitializeMyComponents()
        {
            this.Text = "Система управления парковкой";
            this.Size = new Size(900, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;

            var lblTitle = new Label();
            lblTitle.Text = "Обзор парковочных мест";
            lblTitle.Font = new Font("Arial", 16, FontStyle.Bold);
            lblTitle.Location = new Point(20, 15);
            lblTitle.Size = new Size(300, 30);
            lblTitle.ForeColor = Color.DarkBlue;

            btnLoadSpots = new Button();
            btnLoadSpots.Text = "Обновить статус";
            btnLoadSpots.Location = new Point(20, 60);
            btnLoadSpots.Size = new Size(120, 35);
            btnLoadSpots.BackColor = Color.LightBlue;
            btnLoadSpots.Click += BtnLoadSpots_Click;

            btnOpenParkingForm = new Button();
            btnOpenParkingForm.Text = "Управление парковкой";
            btnOpenParkingForm.Location = new Point(150, 60);
            btnOpenParkingForm.Size = new Size(150, 35);
            btnOpenParkingForm.BackColor = Color.LightGreen;
            btnOpenParkingForm.Click += BtnOpenParkingForm_Click;

            dgvParkingSpots = new DataGridView();
            dgvParkingSpots.Location = new Point(20, 110);
            dgvParkingSpots.Size = new Size(840, 400);
            dgvParkingSpots.ReadOnly = true;
            dgvParkingSpots.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvParkingSpots.BackgroundColor = Color.White;
            dgvParkingSpots.RowHeadersVisible = false;

            var statusLabel = new Label();
            statusLabel.Text = "Для управления въездом/выездом нажмите 'Управление парковкой'";
            statusLabel.Location = new Point(20, 520);
            statusLabel.Size = new Size(500, 20);
            statusLabel.ForeColor = Color.Gray;

            this.Controls.AddRange(new Control[] {
                lblTitle,
                btnLoadSpots,
                btnOpenParkingForm,
                dgvParkingSpots,
                statusLabel
            });
        }

        private void BtnLoadSpots_Click(object sender, EventArgs e)
        {
            LoadParkingSpots();
        }

        private void BtnOpenParkingForm_Click(object sender, EventArgs e)
        {
            ParkingForm parkingForm = new ParkingForm();
            parkingForm.Show();
        }

        private void LoadParkingSpots()
        {
            try
            {
                string query = @"
            SELECT 
                SpotNumber,
                SpotType,
                IsOccupied,
                HourlyRate
            FROM ParkingSpots 
            ORDER BY 
                CASE 
                    WHEN LEFT(SpotNumber, 1) = 'A' THEN 1
                    WHEN LEFT(SpotNumber, 1) = 'B' THEN 2
                    WHEN LEFT(SpotNumber, 1) = 'C' THEN 3
                    WHEN LEFT(SpotNumber, 1) = 'D' THEN 4
                    ELSE 5
                END,
                CAST(SUBSTRING(SpotNumber, 2, 10) AS INT)";

                DataTable spots = dbHelper.ExecuteQuery(query);

                DataTable displayTable = new DataTable();
                displayTable.Columns.Add("Номер места");
                displayTable.Columns.Add("Тип места");
                displayTable.Columns.Add("Статус");
                displayTable.Columns.Add("Тариф в час");

                foreach (DataRow row in spots.Rows)
                {
                    bool isOccupied = Convert.ToBoolean(row["IsOccupied"]);
                    string status = isOccupied ? "Занято" : "Свободно";

                    string spotType = row["SpotType"].ToString();
                    string russianSpotType = spotType == "Standard" ? "Стандарт" : "VIP";

                    displayTable.Rows.Add(
                        row["SpotNumber"].ToString(),
                        russianSpotType,
                        status,
                        row["HourlyRate"]
                    );
                }

                dgvParkingSpots.DataSource = displayTable;

                foreach (DataGridViewRow gridRow in dgvParkingSpots.Rows)
                {
                    if (gridRow.Cells["Статус"].Value?.ToString() == "Занято")
                    {
                        gridRow.DefaultCellStyle.BackColor = Color.LightCoral;
                        gridRow.DefaultCellStyle.ForeColor = Color.DarkRed;
                    }
                    else
                    {
                        gridRow.DefaultCellStyle.BackColor = Color.LightGreen;
                        gridRow.DefaultCellStyle.ForeColor = Color.DarkGreen;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
            }
        }
    }
}
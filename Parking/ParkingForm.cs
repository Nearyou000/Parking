using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace Parking
{
    public partial class ParkingForm : Form
    {
        private DatabaseHelper dbHelper;
        private TextBox txtLicensePlate;
        private ComboBox cmbSpots;
        private Button btnParkVehicle;
        private DataGridView dgvActiveParkings;
        private Button btnExitVehicle;

        public ParkingForm()
        {
            InitializeMyComponents();
            dbHelper = new DatabaseHelper();
            LoadFreeSpots();
            LoadActiveParkings();
        }

        private void InitializeMyComponents()
        {
            this.Text = "Управление парковкой";
            this.Size = new Size(800, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;

            var lblTitle = new Label();
            lblTitle.Text = "Управление парковкой";
            lblTitle.Font = new Font("Arial", 14, FontStyle.Bold);
            lblTitle.Location = new Point(20, 15);
            lblTitle.Size = new Size(400, 25);
            lblTitle.ForeColor = Color.DarkBlue;

            var grpEntry = new GroupBox();
            grpEntry.Text = "Регистрация въезда";
            grpEntry.Location = new Point(20, 50);
            grpEntry.Size = new Size(350, 150);
            grpEntry.Font = new Font("Arial", 9, FontStyle.Bold);

            var lblLicensePlate = new Label { Text = "Гос. номер:", Location = new Point(15, 30), Width = 100 };
            txtLicensePlate = new TextBox { Location = new Point(120, 27), Width = 200 };

            var lblSpot = new Label { Text = "Парковочное место:", Location = new Point(15, 60), Width = 100 };
            cmbSpots = new ComboBox { Location = new Point(120, 57), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };

            btnParkVehicle = new Button
            {
                Text = "Запарковать",
                Location = new Point(120, 90),
                Size = new Size(100, 30),
                BackColor = Color.LightGreen
            };
            btnParkVehicle.Click += BtnParkVehicle_Click;

            grpEntry.Controls.AddRange(new Control[] {
                lblLicensePlate, txtLicensePlate,
                lblSpot, cmbSpots,
                btnParkVehicle
            });

            var grpActive = new GroupBox();
            grpActive.Text = "Активные парковки";
            grpActive.Location = new Point(20, 220);
            grpActive.Size = new Size(740, 300);
            grpActive.Font = new Font("Arial", 9, FontStyle.Bold);

            dgvActiveParkings = new DataGridView();
            dgvActiveParkings.Location = new Point(15, 25);
            dgvActiveParkings.Size = new Size(710, 200);
            dgvActiveParkings.ReadOnly = true;
            dgvActiveParkings.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvActiveParkings.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvActiveParkings.BackgroundColor = Color.White;
            dgvActiveParkings.RowHeadersVisible = false;

            btnExitVehicle = new Button
            {
                Text = "Завершить парковку",
                Location = new Point(15, 240),
                Size = new Size(150, 35),
                BackColor = Color.LightCoral
            };
            btnExitVehicle.Click += BtnExitVehicle_Click;

            grpActive.Controls.AddRange(new Control[] {
                dgvActiveParkings, btnExitVehicle
            });

            var btnRefresh = new Button
            {
                Text = "Обновить данные",
                Location = new Point(600, 530),
                Size = new Size(150, 30)
            };
            btnRefresh.Click += (s, e) => {
                LoadFreeSpots();
                LoadActiveParkings();
            };

            this.Controls.AddRange(new Control[] {
                lblTitle,
                grpEntry,
                grpActive,
                btnRefresh
            });
        }

        private void LoadFreeSpots()
        {
            try
            {
                string query = "SELECT SpotNumber FROM ParkingSpots WHERE IsOccupied = 0 ORDER BY SpotNumber";
                DataTable spots = dbHelper.ExecuteQuery(query);

                cmbSpots.Items.Clear();
                foreach (DataRow row in spots.Rows)
                {
                    cmbSpots.Items.Add(row["SpotNumber"].ToString());
                }

                if (cmbSpots.Items.Count > 0)
                {
                    cmbSpots.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки парковочных мест: {ex.Message}");
            }
        }

        private void LoadActiveParkings()
        {
            try
            {
                string query = @"
                    SELECT 
                        pr.RecordId,
                        v.LicensePlate AS 'Гос. номер',
                        ps.SpotNumber AS 'Место',
                        pr.EntryTime AS 'Время въезда',
                        DATEDIFF(MINUTE, pr.EntryTime, GETDATE()) AS 'Минут на парковке'
                    FROM ParkingRecords pr
                    INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                    INNER JOIN ParkingSpots ps ON pr.SpotId = ps.SpotId
                    WHERE pr.IsActive = 1
                    ORDER BY pr.EntryTime";

                DataTable activeParkings = dbHelper.ExecuteQuery(query);
                dgvActiveParkings.DataSource = activeParkings;

                if (dgvActiveParkings.Columns.Contains("RecordId"))
                {
                    dgvActiveParkings.Columns["RecordId"].Visible = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки активных парковок: {ex.Message}");
            }
        }

        private void BtnParkVehicle_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtLicensePlate.Text) || cmbSpots.SelectedItem == null)
            {
                MessageBox.Show("Заполните гос. номер и выберите парковочное место!");
                return;
            }

            try
            {
                string licensePlate = txtLicensePlate.Text.Trim().ToUpper();
                string spotNumber = cmbSpots.SelectedItem.ToString();

                string checkVehicleQuery = "SELECT VehicleId FROM Vehicles WHERE LicensePlate = @LicensePlate";
                var checkVehicleParams = new SqlParameter[] {
                    new SqlParameter("@LicensePlate", licensePlate)
                };

                object existingVehicleId = dbHelper.ExecuteScalar(checkVehicleQuery, checkVehicleParams);

                int vehicleId;
                if (existingVehicleId != null)
                {
                    vehicleId = Convert.ToInt32(existingVehicleId);
                }
                else
                {
                    string insertVehicleQuery = @"
                        INSERT INTO Vehicles (LicensePlate, VehicleType) 
                        VALUES (@LicensePlate, 'Легковой автомобиль');
                        SELECT SCOPE_IDENTITY();";

                    var insertVehicleParams = new SqlParameter[] {
                        new SqlParameter("@LicensePlate", licensePlate)
                    };

                    vehicleId = Convert.ToInt32(dbHelper.ExecuteScalar(insertVehicleQuery, insertVehicleParams));
                }

                string getSpotIdQuery = "SELECT SpotId FROM ParkingSpots WHERE SpotNumber = @SpotNumber";
                var spotParams = new SqlParameter[] {
                    new SqlParameter("@SpotNumber", spotNumber)
                };
                int spotId = Convert.ToInt32(dbHelper.ExecuteScalar(getSpotIdQuery, spotParams));

                string insertParkingQuery = @"
                    INSERT INTO ParkingRecords (VehicleId, SpotId, EntryTime, IsActive) 
                    VALUES (@VehicleId, @SpotId, @EntryTime, 1)";

                var parkingParams = new SqlParameter[] {
                    new SqlParameter("@VehicleId", vehicleId),
                    new SqlParameter("@SpotId", spotId),
                    new SqlParameter("@EntryTime", DateTime.Now)
                };

                dbHelper.ExecuteNonQuery(insertParkingQuery, parkingParams);

                string updateSpotQuery = "UPDATE ParkingSpots SET IsOccupied = 1 WHERE SpotId = @SpotId";
                dbHelper.ExecuteNonQuery(updateSpotQuery, new SqlParameter[] {
                    new SqlParameter("@SpotId", spotId)
                });

                MessageBox.Show($"Транспортное средство {licensePlate} успешно припарковано на месте {spotNumber}!");

                txtLicensePlate.Clear();
                LoadFreeSpots();
                LoadActiveParkings();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void BtnExitVehicle_Click(object sender, EventArgs e)
        {
            if (dgvActiveParkings.SelectedRows.Count == 0)
            {
                MessageBox.Show("Выберите транспортное средство для выезда!");
                return;
            }

            try
            {
                int recordId = Convert.ToInt32(dgvActiveParkings.SelectedRows[0].Cells["RecordId"].Value);
                string licensePlate = dgvActiveParkings.SelectedRows[0].Cells["Гос. номер"].Value.ToString();
                string spotNumber = dgvActiveParkings.SelectedRows[0].Cells["Место"].Value.ToString();

                string getRateQuery = @"
                    SELECT ps.HourlyRate 
                    FROM ParkingRecords pr 
                    INNER JOIN ParkingSpots ps ON pr.SpotId = ps.SpotId 
                    WHERE pr.RecordId = @RecordId";

                var rateParams = new SqlParameter[] {
                    new SqlParameter("@RecordId", recordId)
                };

                decimal hourlyRate = Convert.ToDecimal(dbHelper.ExecuteScalar(getRateQuery, rateParams));
                int minutesParked = Convert.ToInt32(dgvActiveParkings.SelectedRows[0].Cells["Минут на парковке"].Value);
                decimal totalCost = (minutesParked / 60.0m) * hourlyRate;

                string updateRecordQuery = @"
                    UPDATE ParkingRecords 
                    SET ExitTime = GETDATE(), 
                        TotalCost = @TotalCost, 
                        IsActive = 0 
                    WHERE RecordId = @RecordId";

                var updateParams = new SqlParameter[] {
                    new SqlParameter("@TotalCost", totalCost),
                    new SqlParameter("@RecordId", recordId)
                };

                dbHelper.ExecuteNonQuery(updateRecordQuery, updateParams);

                string freeSpotQuery = "UPDATE ParkingSpots SET IsOccupied = 0 WHERE SpotId IN (SELECT SpotId FROM ParkingRecords WHERE RecordId = @RecordId)";

                dbHelper.ExecuteNonQuery(freeSpotQuery, new SqlParameter[] {
                    new SqlParameter("@RecordId", recordId)
                });

                MessageBox.Show($"Транспортное средство {licensePlate} выехало с места {spotNumber}.\n" +
                              $"Стоимость парковки: {totalCost:F2} руб.");

                LoadFreeSpots();
                LoadActiveParkings();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при выезде: {ex.Message}");
            }
        }
    }
}
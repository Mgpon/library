using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using LibraryApp;

namespace library
{
    public class OrdersForm : Form
    {
        private DataGridView dgvOrders;
        private ComboBox cmbStatus;
        private int selectedOrderId = 0;

        public OrdersForm()
        {
            CreateInterface();
            LoadOrders();
        }

        private void CreateInterface()
        {
            Text = "Управление заказами";
            Size = new Size(1000, 650);
            MinimumSize = new Size(850, 500);
            StartPosition = FormStartPosition.CenterParent;

            Label lblInfo = new Label
            {
                Text = "Заказы пользователей",
                Location = new Point(20, 15),
                AutoSize = true,
                Font = new Font("Arial", 12, FontStyle.Bold)
            };
            Controls.Add(lblInfo);

            dgvOrders = new DataGridView
            {
                Location = new Point(20, 55),
                Size = new Size(940, 430),
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false
            };
            dgvOrders.SelectionChanged += DgvOrders_SelectionChanged;
            Controls.Add(dgvOrders);

            Label lblStatus = new Label
            {
                Text = "Новый статус:",
                Location = new Point(20, 510),
                AutoSize = true
            };
            Controls.Add(lblStatus);

            cmbStatus = new ComboBox
            {
                Location = new Point(115, 506),
                Width = 180,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbStatus.Items.AddRange(new object[] { "Новая", "Одобрена", "Отклонена" });
            cmbStatus.SelectedIndex = 0;
            Controls.Add(cmbStatus);

            Button btnUpdate = new Button
            {
                Text = "Изменить статус",
                Location = new Point(315, 502),
                Size = new Size(150, 35)
            };
            btnUpdate.Click += BtnUpdate_Click;
            Controls.Add(btnUpdate);

            Button btnRefresh = new Button
            {
                Text = "Обновить",
                Location = new Point(480, 502),
                Size = new Size(110, 35)
            };
            btnRefresh.Click += (s, e) => LoadOrders();
            Controls.Add(btnRefresh);

            Button btnClose = new Button
            {
                Text = "Закрыть",
                Location = new Point(850, 555),
                Size = new Size(110, 35)
            };
            btnClose.Click += (s, e) => Close();
            Controls.Add(btnClose);
        }

        private void LoadOrders()
        {
            try
            {
                using (SqlConnection conn = Database.GetConnection())
                {
                    conn.Open();

                    string query = @"
                        SELECT
                            o.OrderId AS [Номер заказа],
                            u.FullName AS [Пользователь],
                            o.OrderDate AS [Дата],
                            o.Status AS [Статус],
                            COUNT(oi.OrderItemId) AS [Количество книг],
                            STRING_AGG(b.Title, N', ') AS [Книги]
                        FROM dbo.Orders o
                        INNER JOIN dbo.Users u ON u.UserId = o.UserId
                        LEFT JOIN dbo.OrderItems oi ON oi.OrderId = o.OrderId
                        LEFT JOIN dbo.Books b ON b.BookId = oi.BookId
                        GROUP BY o.OrderId, u.FullName, o.OrderDate, o.Status
                        ORDER BY o.OrderDate DESC, o.OrderId DESC;";

                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        DataTable table = new DataTable();
                        adapter.Fill(table);
                        dgvOrders.DataSource = table;
                    }
                }

                selectedOrderId = 0;
                if (dgvOrders.Rows.Count > 0)
                    dgvOrders.Rows[0].Selected = true;
                else
                    cmbStatus.SelectedIndex = 0;
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить заказы. Проверьте подключение к базе данных и наличие таблиц Orders и OrderItems.\n\n" + ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка при загрузке заказов:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void DgvOrders_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvOrders.CurrentRow == null ||
                dgvOrders.CurrentRow.Cells["Номер заказа"].Value == null)
            {
                selectedOrderId = 0;
                return;
            }

            selectedOrderId = Convert.ToInt32(
                dgvOrders.CurrentRow.Cells["Номер заказа"].Value);

            string currentStatus = Convert.ToString(
                dgvOrders.CurrentRow.Cells["Статус"].Value);

            int index = cmbStatus.Items.IndexOf(currentStatus);
            if (index >= 0)
                cmbStatus.SelectedIndex = index;
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (selectedOrderId <= 0)
            {
                MessageBox.Show(
                    "Сначала выберите заказ.",
                    "Заказ не выбран",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (cmbStatus.SelectedItem == null)
            {
                MessageBox.Show(
                    "Выберите статус заказа.",
                    "Не выбран статус",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            string newStatus = cmbStatus.SelectedItem.ToString();

            DialogResult answer = MessageBox.Show(
                "Изменить статус заказа №" + selectedOrderId +
                " на «" + newStatus + "»?",
                "Подтверждение",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (answer != DialogResult.Yes)
                return;

            try
            {
                using (SqlConnection conn = Database.GetConnection())
                {
                    conn.Open();

                    string query = @"
                        UPDATE dbo.Orders
                        SET Status = @Status
                        WHERE OrderId = @OrderId;";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 50).Value = newStatus;
                        cmd.Parameters.Add("@OrderId", SqlDbType.Int).Value = selectedOrderId;

                        int affected = cmd.ExecuteNonQuery();

                        if (affected == 0)
                        {
                            MessageBox.Show(
                                "Заказ не найден. Обновите список.",
                                "Информация",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                            LoadOrders();
                            return;
                        }
                    }
                }

                MessageBox.Show(
                    "Статус заказа успешно изменён.",
                    "Готово",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                LoadOrders();
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    "Не удалось изменить статус заказа:\n" + ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Произошла ошибка при изменении заказа:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}

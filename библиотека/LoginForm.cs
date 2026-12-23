using System;
using System.Data.SqlClient;
using System.Windows.Forms;
using LibraryApp;

namespace library
{
    public partial class LoginForm : Form
    {
        public LoginForm()
        {
            InitializeComponent();
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string password = txtPassword.Text;

            lblError.Text = "";

            // Проверяем заполнение полей
            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password))
            {
                lblError.Text = "Заполните все поля!";
                return;
            }

            try
            {
                using (SqlConnection conn = Database.GetConnection())
                {
                    conn.Open();

                    string query = @"
                        SELECT UserId, FullName, RoleId, IsActive
                        FROM Users
                        WHERE Login = @Login
                        AND PasswordHash = @Password";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Login", login);
                        cmd.Parameters.AddWithValue("@Password", password);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                bool isActive =
                                    Convert.ToBoolean(reader["IsActive"]);

                                if (!isActive)
                                {
                                    lblError.Text =
                                        "Учётная запись заблокирована";
                                    return;
                                }

                                int userId =
                                    Convert.ToInt32(reader["UserId"]);

                                string fullName =
                                    reader["FullName"].ToString();

                                int roleId =
                                    Convert.ToInt32(reader["RoleId"]);

                                this.Hide();

                                using (MainForm mainForm =
                                    new MainForm(userId, fullName, roleId))
                                {
                                    mainForm.ShowDialog();
                                }

                                this.Close();
                            }
                            else
                            {
                                lblError.Text =
                                    "Неверный логин или пароль";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка подключения к базе данных:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }
    }
}
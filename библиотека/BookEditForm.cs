using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using LibraryApp;

namespace library
{
    public class BookEditForm : Form
    {
        private int? bookId;

        private TextBox txtTitle;
        private TextBox txtISBN;
        private NumericUpDown numYear;
        private ComboBox cmbGenre;
        private TextBox txtDescription;

        public BookEditForm(int? id = null)
        {
            bookId = id;

            CreateInterface();
            LoadGenres();

            if (bookId.HasValue)
            {
                LoadBook();
            }
        }

        private void CreateInterface()
        {
            Text = bookId.HasValue
                ? "Изменение книги"
                : "Добавление книги";

            Size = new Size(500, 530);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            Label lblTitle = new Label();
            lblTitle.Text = "Название книги:";
            lblTitle.Location = new Point(20, 20);
            lblTitle.AutoSize = true;
            Controls.Add(lblTitle);

            txtTitle = new TextBox();
            txtTitle.Location = new Point(150, 17);
            txtTitle.Width = 300;
            Controls.Add(txtTitle);

            Label lblISBN = new Label();
            lblISBN.Text = "ISBN:";
            lblISBN.Location = new Point(20, 65);
            lblISBN.AutoSize = true;
            Controls.Add(lblISBN);

            txtISBN = new TextBox();
            txtISBN.Location = new Point(150, 62);
            txtISBN.Width = 300;
            Controls.Add(txtISBN);

            Label lblYear = new Label();
            lblYear.Text = "Год издания:";
            lblYear.Location = new Point(20, 110);
            lblYear.AutoSize = true;
            Controls.Add(lblYear);

            numYear = new NumericUpDown();
            numYear.Location = new Point(150, 107);
            numYear.Width = 120;
            numYear.Minimum = 1000;
            numYear.Maximum = 2100;
            numYear.Value = 2020;
            Controls.Add(numYear);

            Label lblGenre = new Label();
            lblGenre.Text = "Жанр:";
            lblGenre.Location = new Point(20, 155);
            lblGenre.AutoSize = true;
            Controls.Add(lblGenre);

            cmbGenre = new ComboBox();
            cmbGenre.Location = new Point(150, 152);
            cmbGenre.Width = 300;
            cmbGenre.DropDownStyle =
                ComboBoxStyle.DropDownList;
            Controls.Add(cmbGenre);

            Label lblDescription = new Label();
            lblDescription.Text = "Описание:";
            lblDescription.Location = new Point(20, 200);
            lblDescription.AutoSize = true;
            Controls.Add(lblDescription);

            txtDescription = new TextBox();
            txtDescription.Location = new Point(150, 197);
            txtDescription.Size = new Size(300, 150);
            txtDescription.Multiline = true;
            txtDescription.ScrollBars = ScrollBars.Vertical;
            Controls.Add(txtDescription);

            Button btnSave = new Button();
            btnSave.Text = "Сохранить";
            btnSave.Location = new Point(150, 390);
            btnSave.Size = new Size(130, 40);
            btnSave.Click += BtnSave_Click;
            Controls.Add(btnSave);

            Button btnCancel = new Button();
            btnCancel.Text = "Отмена";
            btnCancel.Location = new Point(300, 390);
            btnCancel.Size = new Size(130, 40);
            btnCancel.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(btnCancel);
        }

        private void LoadGenres()
        {
            try
            {
                using (SqlConnection conn =
                    Database.GetConnection())
                {
                    conn.Open(); string query =
                        "SELECT GenreId, GenreName " +
                        "FROM Genres ORDER BY GenreName";

                    DataTable table = new DataTable();

                    using (SqlDataAdapter adapter =
                        new SqlDataAdapter(query, conn))
                    {
                        adapter.Fill(table);
                    }

                    cmbGenre.DataSource = table;
                    cmbGenre.DisplayMember = "GenreName";
                    cmbGenre.ValueMember = "GenreId";

                    if (table.Rows.Count > 0)
                        cmbGenre.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки жанров: " + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void LoadBook()
        {
            try
            {
                using (SqlConnection conn =
                    Database.GetConnection())
                {
                    conn.Open();

                    string query = @"
                        SELECT Title, ISBN, PublicationYear,
                               GenreId, Description
                        FROM Books
                        WHERE BookId = @BookId";

                    using (SqlCommand cmd =
                        new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add(
                            "@BookId", SqlDbType.Int).Value =
                            bookId.Value;

                        using (SqlDataReader reader =
                            cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                txtTitle.Text =
                                    reader["Title"].ToString();

                                txtISBN.Text =
                                    reader["ISBN"] == DBNull.Value
                                    ? ""
                                    : reader["ISBN"].ToString();

                                if (reader["PublicationYear"] != DBNull.Value)
                                {
                                    numYear.Value = Convert.ToDecimal(
                                        reader["PublicationYear"]);
                                }

                                txtDescription.Text =
                                    reader["Description"] == DBNull.Value
                                    ? ""
                                    : reader["Description"].ToString();

                                cmbGenre.SelectedValue =
                                    Convert.ToInt32(reader["GenreId"]);
                            }
                            else
                            {
                                MessageBox.Show("Книга не найдена.");
                                Close();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки книги: " + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTitle.Text))
            {
                MessageBox.Show("Введите название книги.");
                txtTitle.Focus();
                return;
            }

            if (cmbGenre.SelectedValue == null)
            {
                MessageBox.Show("Выберите жанр.");
                return;
            }

            try
            {
                using (SqlConnection conn =
                    Database.GetConnection())
                {
                    conn.Open(); string query;

                    if (bookId.HasValue)
                    {
                        query = @"
                            UPDATE Books
                            SET Title = @Title,
                                ISBN = @ISBN,
                                PublicationYear = @Year,
                                GenreId = @GenreId,
                                Description = @Description
                            WHERE BookId = @BookId";
                    }
                    else
                    {
                        query = @"
                            INSERT INTO Books
                                (Title, ISBN, PublicationYear,
                                 GenreId, Description, IsActive)
                            VALUES
                                (@Title, @ISBN, @Year,
                                 @GenreId, @Description, 1)";
                    }

                    using (SqlCommand cmd =
                        new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add(
                            "@Title", SqlDbType.NVarChar, 200).Value =
                            txtTitle.Text.Trim();

                        cmd.Parameters.Add(
                            "@ISBN", SqlDbType.NVarChar, 20).Value =
                            string.IsNullOrWhiteSpace(txtISBN.Text)
                            ? (object)DBNull.Value
                            : txtISBN.Text.Trim();

                        cmd.Parameters.Add(
                            "@Year", SqlDbType.Int).Value =
                            Convert.ToInt32(numYear.Value);

                        cmd.Parameters.Add(
                            "@GenreId", SqlDbType.Int).Value =
                            Convert.ToInt32(cmbGenre.SelectedValue);

                        cmd.Parameters.Add(
                            "@Description", SqlDbType.NVarChar, -1).Value =
                            string.IsNullOrWhiteSpace(txtDescription.Text)
                            ? (object)DBNull.Value
                            : txtDescription.Text.Trim();

                        if (bookId.HasValue)
                        {
                            cmd.Parameters.Add(
                                "@BookId", SqlDbType.Int).Value =
                                bookId.Value;
                        }

                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show(
                    bookId.HasValue
                    ? "Книга успешно изменена!"
                    : "Книга успешно добавлена!",
                    "Готово",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить книгу: " + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using LibraryApp;

namespace library
{
    public partial class MainForm : Form
    {
        private int userId;
        private string fullName;
        private int roleId;

        private TextBox txtSearch;
        private ComboBox cmbGenre;
        private ComboBox cmbSort;
        private DataGridView dgvBooks;

        private bool initializing = true;

        public MainForm(int id, string name, int role)
        {
            InitializeComponent();

            userId = id;
            fullName = name;
            roleId = role;

            CreateInterface();
            LoadGenres();

            initializing = false;
            LoadBooks();
        }

        private void CreateInterface()
        {
            Controls.Clear();

            Text = "Библиотека — каталог книг";
            Size = new Size(1000, 680);
            MinimumSize = new Size(1000, 680);
            StartPosition = FormStartPosition.CenterScreen;

            Label lblWelcome = new Label();
            lblWelcome.Text = "Добро пожаловать, " + fullName;
            lblWelcome.Location = new Point(20, 15);
            lblWelcome.AutoSize = true;
            lblWelcome.Font = new Font("Arial", 12, FontStyle.Bold);
            Controls.Add(lblWelcome);

            Label lblSearch = new Label();
            lblSearch.Text = "Поиск:";
            lblSearch.Location = new Point(20, 65);
            lblSearch.AutoSize = true;
            Controls.Add(lblSearch);

            txtSearch = new TextBox();
            txtSearch.Location = new Point(90, 62);
            txtSearch.Width = 200;
            Controls.Add(txtSearch);

            Label lblGenre = new Label();
            lblGenre.Text = "Жанр:";
            lblGenre.Location = new Point(310, 65);
            lblGenre.AutoSize = true;
            Controls.Add(lblGenre);

            cmbGenre = new ComboBox();
            cmbGenre.Location = new Point(360, 62);
            cmbGenre.Width = 150;
            cmbGenre.DropDownStyle = ComboBoxStyle.DropDownList;
            Controls.Add(cmbGenre);

            Label lblSort = new Label();
            lblSort.Text = "Сортировка:";
            lblSort.Location = new Point(530, 65);
            lblSort.AutoSize = true;
            Controls.Add(lblSort);

            cmbSort = new ComboBox();
            cmbSort.Location = new Point(620, 62);
            cmbSort.Width = 180;
            cmbSort.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbSort.Items.Add("По названию");
            cmbSort.Items.Add("По году (возрастание)");
            cmbSort.Items.Add("По году (убывание)");
            cmbSort.SelectedIndex = 0;
            Controls.Add(cmbSort);

            Button btnSearch = new Button();
            btnSearch.Text = "Найти";
            btnSearch.Location = new Point(820, 60);
            btnSearch.Width = 100;
            btnSearch.Click += (s, e) => LoadBooks();
            Controls.Add(btnSearch);

            dgvBooks = new DataGridView();
            dgvBooks.Location = new Point(20, 110);
            dgvBooks.Size = new Size(900, 450);
            dgvBooks.ReadOnly = true;
            dgvBooks.AllowUserToAddRows = false;
            dgvBooks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvBooks.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvBooks.MultiSelect = false;
            Controls.Add(dgvBooks);

            if (roleId == 1)
            {
                Button btnAddBook = new Button();
                btnAddBook.Text = "Добавить книгу";
                btnAddBook.Location = new Point(20, 575);
                btnAddBook.Size = new Size(150, 35);
                btnAddBook.Click += BtnAddBook_Click;
                Controls.Add(btnAddBook);

                Button btnEditBook = new Button();
                btnEditBook.Text = "Изменить книгу";
                btnEditBook.Location = new Point(190, 575);
                btnEditBook.Size = new Size(150, 35);
                btnEditBook.Click += BtnEditBook_Click;
                Controls.Add(btnEditBook);
            }

            if (roleId == 1 || roleId == 2)
            {
                Button btnOrders = new Button();
                btnOrders.Text = "Управление заказами";
                btnOrders.Location = new Point(360, 575);
                btnOrders.Size = new Size(180, 35);
                btnOrders.Click += BtnOrders_Click;
                Controls.Add(btnOrders);
            }

            if (roleId == 3)
            {
                Button btnAddToCart = new Button();
                btnAddToCart.Text = "В корзину";
                btnAddToCart.Location = new Point(20, 575);
                btnAddToCart.Size = new Size(150, 35);
                btnAddToCart.Click += BtnAddToCart_Click;
                Controls.Add(btnAddToCart);

                Button btnOpenCart = new Button();
                btnOpenCart.Text = "Моя корзина";
                btnOpenCart.Location = new Point(190, 575);
                btnOpenCart.Size = new Size(150, 35);
                btnOpenCart.Click += BtnOpenCart_Click;
                Controls.Add(btnOpenCart);
            }

            Button btnExit = new Button();
            btnExit.Text = "Выйти";
            btnExit.Location = new Point(810, 575);
            btnExit.Size = new Size(110, 35);
            btnExit.Click += BtnExit_Click;
            Controls.Add(btnExit);

            cmbGenre.SelectedIndexChanged += (s, e) =>
            {
                if (!initializing)
                    LoadBooks();
            };

            cmbSort.SelectedIndexChanged += (s, e) =>
            {
                if (!initializing)
                    LoadBooks();
            };
        }

        private void BtnOrders_Click(object sender, EventArgs e)
        {
            try
            {
                using (OrdersForm form = new OrdersForm())
                {
                    form.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось открыть управление заказами:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void BtnOpenCart_Click(object sender, EventArgs e)
        {
            try
            {
                using (CartForm form = new CartForm(userId))
                {
                    form.ShowDialog(this);
                }

                LoadBooks();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось открыть корзину:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void BtnExit_Click(object sender, EventArgs e)
        {
            DialogResult answer = MessageBox.Show(
                "Вы действительно хотите выйти из приложения?",
                "Выход",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (answer == DialogResult.Yes)
                Application.Exit();
        }

        private void LoadGenres()
        {
            try
            {
                using (SqlConnection conn = Database.GetConnection())
                {
                    conn.Open();

                    string query =
                        "SELECT GenreId, GenreName " +
                        "FROM dbo.Genres ORDER BY GenreName";

                    using (SqlDataAdapter adapter =
                        new SqlDataAdapter(query, conn))
                    {
                        DataTable table = new DataTable();
                        adapter.Fill(table);

                        DataRow allRow = table.NewRow();
                        allRow["GenreId"] = DBNull.Value;
                        allRow["GenreName"] = "Все жанры";
                        table.Rows.InsertAt(allRow, 0);

                        cmbGenre.DataSource = table;
                        cmbGenre.DisplayMember = "GenreName";
                        cmbGenre.ValueMember = "GenreId";
                        cmbGenre.SelectedIndex = 0;
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить список жанров. Проверьте подключение к базе данных.\n\n" +
                    ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Произошла ошибка при загрузке жанров:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void LoadBooks()
        {
            if (dgvBooks == null || txtSearch == null ||
                cmbSort == null || cmbGenre == null)
                return;

            try
            {
                using (SqlConnection conn = Database.GetConnection())
                {
                    conn.Open();

                    string orderBy = "b.Title ASC";

                    if (cmbSort.SelectedIndex == 1)
                        orderBy = "b.PublicationYear ASC, b.Title ASC";
                    else if (cmbSort.SelectedIndex == 2)
                        orderBy = "b.PublicationYear DESC, b.Title ASC";

                    string query = @"
                        SELECT
                            b.BookId,
                            b.Title AS [Название],
                            b.ISBN AS [ISBN],
                            b.PublicationYear AS [Год],
                            g.GenreName AS [Жанр],
                            b.Description AS [Описание]
                        FROM dbo.Books b
                        LEFT JOIN dbo.Genres g
                            ON b.GenreId = g.GenreId
                        WHERE b.IsActive = 1
                          AND b.Title LIKE @Search";

                    bool filterByGenre =
                        cmbGenre.SelectedValue != null &&
                        cmbGenre.SelectedValue != DBNull.Value &&
                        cmbGenre.SelectedValue is int;

                    if (filterByGenre)
                        query += " AND b.GenreId = @GenreId";

                    query += " ORDER BY " + orderBy;

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add(
                            "@Search", SqlDbType.NVarChar, 200).Value =
                            "%" + txtSearch.Text.Trim() + "%";

                        if (filterByGenre)
                        {
                            cmd.Parameters.Add(
                                "@GenreId", SqlDbType.Int).Value =
                                Convert.ToInt32(cmbGenre.SelectedValue);
                        }

                        DataTable table = new DataTable();

                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            adapter.Fill(table);
                        }

                        dgvBooks.DataSource = table;

                        if (dgvBooks.Columns.Contains("BookId"))
                            dgvBooks.Columns["BookId"].Visible = false;
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить каталог книг. Проверьте подключение к базе данных.\n\n" +
                    ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Произошла ошибка при загрузке книг:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void BtnAddToCart_Click(object sender, EventArgs e)
        {
            if (dgvBooks.CurrentRow == null ||
                !dgvBooks.Columns.Contains("BookId") ||
                dgvBooks.CurrentRow.Cells["BookId"].Value == null)
            {
                MessageBox.Show(
                    "Сначала выберите книгу из каталога.",
                    "Книга не выбрана",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            int bookId = Convert.ToInt32(
                dgvBooks.CurrentRow.Cells["BookId"].Value);

            try
            {
                using (SqlConnection conn = Database.GetConnection())
                {
                    conn.Open();

                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            int cartId = 0;

                            string findCartQuery = @"
                                SELECT CartId
                                FROM dbo.Cart WITH (UPDLOCK, HOLDLOCK)
                                WHERE UserId = @UserId
                                  AND IsActive = 1;";

                            using (SqlCommand cmd = new SqlCommand(
                                findCartQuery, conn, transaction))
                            {
                                cmd.Parameters.Add(
                                    "@UserId", SqlDbType.Int).Value = userId;

                                object result = cmd.ExecuteScalar();

                                if (result != null && result != DBNull.Value)
                                    cartId = Convert.ToInt32(result);
                            }

                            if (cartId == 0)
                            {
                                string createCartQuery = @"
                                    INSERT INTO dbo.Cart (UserId, IsActive)
                                    VALUES (@UserId, 1);

                                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                                using (SqlCommand cmd = new SqlCommand(
                                    createCartQuery, conn, transaction))
                                {
                                    cmd.Parameters.Add(
                                        "@UserId", SqlDbType.Int).Value = userId;

                                    cartId = Convert.ToInt32(cmd.ExecuteScalar());
                                }
                            }

                            string checkQuery = @"
                                SELECT COUNT(*)
                                FROM dbo.CartItems
                                WHERE CartId = @CartId
                                  AND BookId = @BookId;";

                            int exists;

                            using (SqlCommand cmd = new SqlCommand(
                                checkQuery, conn, transaction))
                            {
                                cmd.Parameters.Add(
                                    "@CartId", SqlDbType.Int).Value = cartId;
                                cmd.Parameters.Add(
                                    "@BookId", SqlDbType.Int).Value = bookId;

                                exists = Convert.ToInt32(cmd.ExecuteScalar());
                            }

                            if (exists > 0)
                            {
                                transaction.Commit();
                                MessageBox.Show(
                                    "Эта книга уже есть в корзине.",
                                    "Корзина",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Information);
                                return;
                            }

                            string insertQuery = @"
                                INSERT INTO dbo.CartItems (CartId, BookId)
                                VALUES (@CartId, @BookId);";

                            using (SqlCommand cmd = new SqlCommand(
                                insertQuery, conn, transaction))
                            {
                                cmd.Parameters.Add(
                                    "@CartId", SqlDbType.Int).Value = cartId;
                                cmd.Parameters.Add(
                                    "@BookId", SqlDbType.Int).Value = bookId;

                                cmd.ExecuteNonQuery();
                            }

                            transaction.Commit();

                            MessageBox.Show(
                                "Книга успешно добавлена в корзину!",
                                "Корзина",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    "Ошибка базы данных при добавлении книги в корзину:\n" +
                    ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось добавить книгу в корзину:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void BtnAddBook_Click(object sender, EventArgs e)
        {
            try
            {
                using (BookEditForm form = new BookEditForm())
                {
                    if (form.ShowDialog(this) == DialogResult.OK)
                        LoadBooks();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось открыть окно добавления книги:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void BtnEditBook_Click(object sender, EventArgs e)
        {
            if (dgvBooks.CurrentRow == null ||
                !dgvBooks.Columns.Contains("BookId") ||
                dgvBooks.CurrentRow.Cells["BookId"].Value == null)
            {
                MessageBox.Show(
                    "Сначала выберите книгу для редактирования.",
                    "Книга не выбрана",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            int bookId = Convert.ToInt32(
                dgvBooks.CurrentRow.Cells["BookId"].Value);

            try
            {
                using (BookEditForm form = new BookEditForm(bookId))
                {
                    if (form.ShowDialog(this) == DialogResult.OK)
                        LoadBooks();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось открыть окно редактирования книги:\n" +
                    ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}

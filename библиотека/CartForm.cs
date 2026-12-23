using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using LibraryApp;

namespace library
{
    public partial class CartForm : Form
    {
        private readonly int userId;
        private DataGridView dgvCart;

        public CartForm(int id)
        {
            userId = id;

            CreateInterface();
            LoadCart();
        }

        private void CreateInterface()
        {
            Text = "Моя корзина";
            Size = new Size(850, 500);
            StartPosition = FormStartPosition.CenterParent;

            Label lblTitle = new Label();
            lblTitle.Text = "Книги в моей корзине";
            lblTitle.Font = new Font("Arial", 14, FontStyle.Bold);
            lblTitle.Location = new Point(20, 15);
            lblTitle.AutoSize = true;
            Controls.Add(lblTitle);

            dgvCart = new DataGridView();
            dgvCart.Location = new Point(20, 55);
            dgvCart.Size = new Size(790, 320);
            dgvCart.ReadOnly = true;
            dgvCart.AllowUserToAddRows = false;
            dgvCart.MultiSelect = false;
            dgvCart.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvCart.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            Controls.Add(dgvCart);

            Button btnDelete = new Button();
            btnDelete.Text = "Удалить выбранную книгу";
            btnDelete.Location = new Point(20, 395);
            btnDelete.Size = new Size(210, 35);
            btnDelete.Click += BtnDelete_Click;
            Controls.Add(btnDelete);

            Button btnRefresh = new Button();
            btnRefresh.Text = "Обновить";
            btnRefresh.Location = new Point(245, 395);
            btnRefresh.Size = new Size(110, 35);
            btnRefresh.Click += (s, e) => LoadCart();
            Controls.Add(btnRefresh);

            Button btnOrder = new Button();
            btnOrder.Text = "Оформить заявку";
            btnOrder.Location = new Point(375, 395);
            btnOrder.Size = new Size(170, 35);
            btnOrder.Click += BtnOrder_Click;
            Controls.Add(btnOrder);

            Button btnClose = new Button();
            btnClose.Text = "Закрыть";
            btnClose.Location = new Point(700, 395);
            btnClose.Size = new Size(110, 35);
            btnClose.Click += (s, e) => Close();
            Controls.Add(btnClose);
        }

        private void LoadCart()
        {
            try
            {
                using (SqlConnection conn = Database.GetConnection())
                {
                    conn.Open();

                    string query = @"
                        SELECT
                            ci.CartItemId,
                            b.Title AS [Название],
                            b.ISBN AS [ISBN],
                            b.PublicationYear AS [Год],
                            g.GenreName AS [Жанр]
                        FROM dbo.Cart c
                        INNER JOIN dbo.CartItems ci
                            ON c.CartId = ci.CartId
                        INNER JOIN dbo.Books b
                            ON ci.BookId = b.BookId
                        LEFT JOIN dbo.Genres g
                            ON b.GenreId = g.GenreId
                        WHERE c.UserId = @UserId
                          AND c.IsActive = 1
                        ORDER BY ci.AddedAt DESC;";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

                        DataTable table = new DataTable();

                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            adapter.Fill(table);
                        }

                        dgvCart.DataSource = table;

                        if (dgvCart.Columns.Contains("CartItemId"))
                            dgvCart.Columns["CartItemId"].Visible = false;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить корзину:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (dgvCart.CurrentRow == null ||
                dgvCart.CurrentRow.Cells["CartItemId"].Value == null)
            {
                MessageBox.Show("Сначала выберите книгу.");
                return;
            }

            int cartItemId = Convert.ToInt32(
                dgvCart.CurrentRow.Cells["CartItemId"].Value);

            DialogResult answer = MessageBox.Show(
                "Удалить выбранную книгу из корзины?",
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
                        DELETE ci
                        FROM dbo.CartItems ci
                        INNER JOIN dbo.Cart c
                            ON ci.CartId = c.CartId
                        WHERE ci.CartItemId = @CartItemId
                          AND c.UserId = @UserId
                          AND c.IsActive = 1;";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@CartItemId", SqlDbType.Int).Value = cartItemId;
                        cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

                        int affected = cmd.ExecuteNonQuery();

                        if (affected > 0)
                        {
                            MessageBox.Show("Книга удалена из корзины.");
                        }
                        else
                        {
                            MessageBox.Show("Книгу не удалось найти в вашей корзине.");
                        }
                    }
                }

                LoadCart();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось удалить книгу:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void BtnOrder_Click(object sender, EventArgs e)
        {
            DialogResult answer = MessageBox.Show(
                "Оформить заявку на все книги из корзины?",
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

                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            int cartId;

                            string findCartQuery = @"
                                SELECT CartId
                                FROM dbo.Cart
                                WHERE UserId = @UserId
                                  AND IsActive = 1;";

                            using (SqlCommand findCart = new SqlCommand(
                                findCartQuery, conn, transaction))
                            {
                                findCart.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

                                object result = findCart.ExecuteScalar();

                                if (result == null)
                                {
                                    transaction.Rollback();
                                    MessageBox.Show("Корзина пуста.");
                                    return;
                                }

                                cartId = Convert.ToInt32(result);
                            }

                            string countQuery = @"
                                SELECT COUNT(*)
                                FROM dbo.CartItems
                                WHERE CartId = @CartId;";

                            int itemCount;

                            using (SqlCommand countCommand = new SqlCommand(
                                countQuery, conn, transaction))
                            {
                                countCommand.Parameters.Add("@CartId", SqlDbType.Int).Value = cartId;
                                itemCount = Convert.ToInt32(countCommand.ExecuteScalar());
                            }

                            if (itemCount == 0)
                            {
                                transaction.Rollback();
                                MessageBox.Show("Корзина пуста. Добавьте хотя бы одну книгу.");
                                return;
                            }

                            int orderId;

                            string createOrderQuery = @"
                                INSERT INTO dbo.Orders (UserId, Status)
                                OUTPUT INSERTED.OrderId
                                VALUES (@UserId, N'Новая');";

                            using (SqlCommand createOrder = new SqlCommand(
                                createOrderQuery, conn, transaction))
                            {
                                createOrder.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                                orderId = Convert.ToInt32(createOrder.ExecuteScalar());
                            }

                            string copyItemsQuery = @"
                                INSERT INTO dbo.OrderItems (OrderId, BookId)
                                SELECT @OrderId, BookId
                                FROM dbo.CartItems
                                WHERE CartId = @CartId;";

                            using (SqlCommand copyItems = new SqlCommand(
                                copyItemsQuery, conn, transaction))
                            {
                                copyItems.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
                                copyItems.Parameters.Add("@CartId", SqlDbType.Int).Value = cartId;
                                copyItems.ExecuteNonQuery();
                            }

                            string clearCartQuery = @"
                                DELETE FROM dbo.CartItems
                                WHERE CartId = @CartId;";

                            using (SqlCommand clearCart = new SqlCommand(
                                clearCartQuery, conn, transaction))
                            {
                                clearCart.Parameters.Add("@CartId", SqlDbType.Int).Value = cartId;
                                clearCart.ExecuteNonQuery();
                            }

                            transaction.Commit();

                            MessageBox.Show(
                                "Заявка №" + orderId + " успешно оформлена!",
                                "Готово",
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

                LoadCart();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось оформить заявку:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}

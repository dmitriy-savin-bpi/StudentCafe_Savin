using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace StudentCafe_Savin
{
    public partial class OrdersForm : Form
    {
        string connectionString = @"Data Source=DESKTOP-U8E8QVF\SQLEXPRESS;Initial Catalog=StudentCafe_Savin;Integrated Security=True";

        public OrdersForm()
        {
            InitializeComponent();
        }

        private void OrdersForm_Load(object sender, EventArgs e)
        {
            this.ordersTableAdapter.Fill(this.studentCafe_SavinDataSet.Orders);
            comboBoxStatus.SelectedIndex = 0;
        }

        // ==========================================
        // СОХРАНЕНИЕ (ДОБАВЛЕНИЕ) НОВОГО ЗАКАЗА
        // ==========================================
        private void ordersBindingNavigatorSaveItem_Click(object sender, EventArgs e)
        {
            this.Validate();
            this.ordersBindingSource.EndEdit();

            DataRowView currentRow = (DataRowView)ordersBindingSource.Current;

            if (currentRow != null && currentRow.Row.RowState == DataRowState.Added)
            {
                try
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        string query = @"
                            INSERT INTO Orders (OrderDate, EmployeeID, Status) 
                            VALUES (@OrderDate, @EmployeeID, @Status);
                            SELECT SCOPE_IDENTITY();";

                        SqlCommand cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@OrderDate", currentRow["OrderDate"]);
                        cmd.Parameters.AddWithValue("@EmployeeID", currentRow["EmployeeID"]);
                        cmd.Parameters.AddWithValue("@Status", currentRow["Status"]);

                        int newId = Convert.ToInt32(cmd.ExecuteScalar());
                        currentRow["OrderID"] = newId;
                        currentRow.Row.AcceptChanges();

                        this.ordersTableAdapter.Fill(this.studentCafe_SavinDataSet.Orders);
                        MessageBox.Show($"Заказ успешно добавлен! Новый ID: {newId}", "Успех");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка при сохранении: " + ex.Message, "Ошибка");
                    currentRow.Row.RejectChanges();
                }
            }
            else
            {
                try
                {
                    this.tableAdapterManager.UpdateAll(this.studentCafe_SavinDataSet);
                    MessageBox.Show("Изменения сохранены.", "Успех");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка при обновлении: " + ex.Message, "Ошибка");
                }
            }
        }

        // ==========================================
        // ФИЛЬТРАЦИЯ И ПОИСК
        // ==========================================
        private void buttonFilter_Click(object sender, EventArgs e)
        {
            string filter = "";
            if (!string.IsNullOrEmpty(textBoxSearch.Text))
            {
                if (int.TryParse(textBoxSearch.Text, out int id))
                    filter = "OrderID = " + id;
            }
            if (comboBoxStatus.Text != "Все" && !string.IsNullOrEmpty(comboBoxStatus.Text))
            {
                if (filter != "") filter += " AND ";
                filter += "Status = '" + comboBoxStatus.Text + "'";
            }
            ordersBindingSource.Filter = filter;
        }

        private void buttonShowAll_Click(object sender, EventArgs e)
        {
            ordersBindingSource.Filter = "";
            textBoxSearch.Text = "";
            comboBoxStatus.SelectedIndex = 0;
        }

        // ==========================================
        // СОРТИРОВКА
        // ==========================================
        private void buttonSort_Click(object sender, EventArgs e)
        {
            if (ordersDataGridView.Columns["dataGridViewTextBoxColumn2"] != null)
            {
                ordersDataGridView.Sort(ordersDataGridView.Columns["dataGridViewTextBoxColumn2"], System.ComponentModel.ListSortDirection.Descending);
            }
        }

        // ==========================================
        // АГРЕГАТНЫЕ ФУНКЦИИ
        // ==========================================
        private void buttonTotal_Click(object sender, EventArgs e)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    string query = "SELECT SUM(TotalPrice) FROM Order_Details";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value)
                        MessageBox.Show("Общая выручка: " + Convert.ToDecimal(result).ToString("C"), "Итого");
                    else
                        MessageBox.Show("Нет данных.", "Итого");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка: " + ex.Message);
                }
            }
        }

        private void buttonTopDish_Click(object sender, EventArgs e)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    string query = @"
                        SELECT TOP 1 mi.ItemName, SUM(od.Quantity) AS TotalSold
                        FROM Order_Details od
                        INNER JOIN Menu_Items mi ON od.ItemID = mi.ItemID
                        GROUP BY mi.ItemName
                        ORDER BY TotalSold DESC";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    SqlDataReader reader = cmd.ExecuteReader();
                    if (reader.Read())
                        MessageBox.Show($"Самое популярное блюдо: {reader["ItemName"]} (продано {reader["TotalSold"]} порций)", "Популярное блюдо");
                    else
                        MessageBox.Show("Нет данных.", "Популярное блюдо");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка: " + ex.Message);
                }
            }
        }

        private void buttonTopEmployee_Click(object sender, EventArgs e)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    string query = @"
                        SELECT TOP 1 e.FullName, COUNT(o.OrderID) AS OrderCount
                        FROM Orders o
                        INNER JOIN Employees e ON o.EmployeeID = e.EmployeeID
                        GROUP BY e.FullName
                        ORDER BY OrderCount DESC";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    SqlDataReader reader = cmd.ExecuteReader();
                    if (reader.Read())
                        MessageBox.Show($"Лучший официант: {reader["FullName"]} (обработано {reader["OrderCount"]} заказов)", "Лучший официант");
                    else
                        MessageBox.Show("Нет данных.", "Лучший официант");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка: " + ex.Message);
                }
            }
        }

        // ==========================================
        // СУММА ПО КОНКРЕТНОМУ ЗАКАЗУ (КЛИК ПО СТРОКЕ)
        // ==========================================
        private void ordersDataGridView_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            int orderId = Convert.ToInt32(ordersDataGridView.Rows[e.RowIndex].Cells[0].Value);

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    string query = "SELECT SUM(TotalPrice) FROM Order_Details WHERE OrderID = @OrderID";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@OrderID", orderId);
                    object result = cmd.ExecuteScalar();

                    if (result != DBNull.Value)
                        MessageBox.Show($"Сумма заказа №{orderId}: {Convert.ToDecimal(result).ToString("C")}", "Сумма заказа");
                    else
                        MessageBox.Show($"В заказе №{orderId} нет блюд.", "Сумма заказа");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка: " + ex.Message);
                }
            }
        }
    }
}
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace StudentCafe_Savin
{
    public partial class OrdersForm : Form
    {
        // Строка подключения берется из App.config автоматически
        string connectionString = Properties.Settings.Default.StudentCafe_SavinConnectionString;

        public OrdersForm()
        {
            InitializeComponent();
        }

        // ==========================================
        // ЗАГРУЗКА ДАННЫХ ПРИ ОТКРЫТИИ ФОРМЫ
        // ==========================================
        private void OrdersForm_Load(object sender, EventArgs e)
        {
            // Заполняем DataGridView данными из таблицы Orders
            this.ordersTableAdapter.Fill(this.studentCafe_SavinDataSet.Orders);
            // Устанавливаем "Все" в ComboBox для фильтрации
            comboBoxStatus.SelectedIndex = 0;
        }

        // ==========================================
        // ДОБАВЛЕНИЕ НОВОГО ЗАКАЗА (через прямой SQL)
        // ==========================================
        private void ordersBindingNavigatorSaveItem_Click(object sender, EventArgs e)
        {
            // Завершаем редактирование ячейки
            this.Validate();
            this.ordersBindingSource.EndEdit();

            // Получаем текущую строку
            DataRowView currentRow = (DataRowView)ordersBindingSource.Current;

            // Если строка новая (добавлена через кнопку "+")
            if (currentRow != null && currentRow.Row.RowState == DataRowState.Added)
            {
                try
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        // SQL-запрос на вставку (OrderID не указываем, он автоматический)
                        string query = @"
                            INSERT INTO Orders (OrderDate, EmployeeID, Status) 
                            VALUES (@OrderDate, @EmployeeID, @Status);
                            SELECT SCOPE_IDENTITY();";

                        SqlCommand cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@OrderDate", currentRow["OrderDate"]);
                        cmd.Parameters.AddWithValue("@EmployeeID", currentRow["EmployeeID"]);
                        cmd.Parameters.AddWithValue("@Status", currentRow["Status"]);

                        // Выполняем и получаем новый ID
                        int newId = Convert.ToInt32(cmd.ExecuteScalar());
                        currentRow["OrderID"] = newId;
                        currentRow.Row.AcceptChanges();

                        // Обновляем таблицу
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
                // Если строка изменена (не добавлена) — стандартное обновление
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

            // Если введен ID — фильтруем по нему
            if (!string.IsNullOrEmpty(textBoxSearch.Text))
            {
                if (int.TryParse(textBoxSearch.Text, out int id))
                    filter = "OrderID = " + id;
            }

            // Если выбран статус (не "Все") — добавляем условие
            if (comboBoxStatus.Text != "Все" && !string.IsNullOrEmpty(comboBoxStatus.Text))
            {
                if (filter != "") filter += " AND ";
                filter += "Status = '" + comboBoxStatus.Text + "'";
            }

            // Применяем фильтр к BindingSource
            ordersBindingSource.Filter = filter;
        }

        // Сброс фильтров
        private void buttonShowAll_Click(object sender, EventArgs e)
        {
            ordersBindingSource.Filter = "";
            textBoxSearch.Text = "";
            comboBoxStatus.SelectedIndex = 0;
        }

        // ==========================================
        // СОРТИРОВКА (по дате, по убыванию)
        // ==========================================
        private void buttonSort_Click(object sender, EventArgs e)
        {
            // Проверяем, есть ли столбец с датой
            if (ordersDataGridView.Columns["dataGridViewTextBoxColumn2"] != null)
            {
                // Сортируем по убыванию (Descending)
                ordersDataGridView.Sort(
                    ordersDataGridView.Columns["dataGridViewTextBoxColumn2"], 
                    System.ComponentModel.ListSortDirection.Descending);
            }
        }

        // ==========================================
        // АГРЕГАТ: ОБЩАЯ ВЫРУЧКА
        // ==========================================
        private void buttonTotal_Click(object sender, EventArgs e)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    // Сумма всех TotalPrice из таблицы Order_Details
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

        // ==========================================
        // АГРЕГАТ: ПОПУЛЯРНОЕ БЛЮДО
        // ==========================================
        private void buttonTopDish_Click(object sender, EventArgs e)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    // Группируем по названию блюда, суммируем количество, берем первое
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

        // ==========================================
        // АГРЕГАТ: ЛУЧШИЙ ОФИЦИАНТ
        // ==========================================
        private void buttonTopEmployee_Click(object sender, EventArgs e)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    // Группируем по ФИО, считаем заказы, берем первого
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

            // Берем OrderID из первой колонки (индекс 0)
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

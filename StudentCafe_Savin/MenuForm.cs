using System;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace StudentCafe_Savin
{
    public partial class MenuForm : Form
    {
        string connectionString = @"Data Source=DESKTOP-U8E8QVF\SQLEXPRESS;Initial Catalog=StudentCafe_Savin;Integrated Security=True";

        public MenuForm()
        {
            InitializeComponent();
        }

        private void MenuForm_Load(object sender, EventArgs e)
        {
            this.menu_ItemsTableAdapter.Fill(this.studentCafe_SavinDataSet.Menu_Items);
        }

        private void buttonCheapDrinks2_Click(object sender, EventArgs e)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    string query = @"
                        SELECT ItemName, Price 
                        FROM Menu_Items 
                        WHERE CategoryID = 1 AND Price < 150";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    SqlDataReader reader = cmd.ExecuteReader();

                    string result = "Позиции меню (Напитки < 150 руб.):\n\n";
                    while (reader.Read())
                    {
                        result += $"{reader["ItemName"]} — {Convert.ToDecimal(reader["Price"]):F2} руб.\n";
                    }

                    if (result == "Позиции меню (Напитки < 150 руб.):\n\n")
                        MessageBox.Show("Нет позиций, удовлетворяющих условию.", "Результат");
                    else
                        MessageBox.Show(result, "Результат");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка: " + ex.Message);
                }
            }
        }

        private void menu_ItemsBindingNavigatorSaveItem_Click(object sender, EventArgs e)
        {
            this.Validate();
            this.menu_ItemsBindingSource.EndEdit();
            this.tableAdapterManager.UpdateAll(this.studentCafe_SavinDataSet);
        }
    }
}
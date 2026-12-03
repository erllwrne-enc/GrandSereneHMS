using GrandSereneHotel.DatabaseAccess;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HotelGrandSerene.CustomerModule.ucCustomerpnl
{
    public partial class ucFoodorder : UserControl
    {
        // Stores all food items added to the customer's cart.
        // Each item is represented by the CartItem class (seperate class) it is named CartItem in ucCustomerpnl folder
        private List<CartItem> cartItems = new List<CartItem>();

        // Stores the food records retrieved from the FOOD database table.
        private List<FoodMenuItem> foodMenuItems = new List<FoodMenuItem>();

        // Holds dynamically generated food cards from the database.
        private FlowLayoutPanel foodListPanel;

        // Stores the ID of the currently logged-in customer.
        public int AuthenticatedCustomerID { get; set; }

        // Stores the active reservation ID of the logged-in customer.
        public int ActiveReservationID { get; private set; }

        // Stores the reservation ID that will be linked to the food order.
        public int OrderReservationID { get { return ActiveReservationID; } }

        // Stores the ID of the most recently saved food order.
        public int LastSavedOrderID { get; private set; }

        public ucFoodorder()
        {
            InitializeComponent();

            // Prepare the container for dynamically generated food cards.
            InitializeDynamicFoodPanel();

            // Load available food records from SQL Server.
            LoadFoodMenu();

            // Generate food cards using the database records.
            GenerateFoodCards();
        }


        private void GenerateFoodCards()
        {
            // Remove previously generated food cards.
            foodListPanel.Controls.Clear();

            // Create one card for every available food record.
            foreach (FoodMenuItem food in foodMenuItems)
            {
                // Create the main food card.
                Panel foodCard = new Panel
                {
                    Size = new Size(1140, 145),
                    BackColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle,
                    Margin = new Padding(5, 5, 5, 10),

                    // Store the database category for filtering.
                    Tag = food.Category
                };

                // Display the food name.
                Label nameLabel = new Label
                {
                    Text = food.FoodName,
                    Location = new Point(30, 12),
                    Size = new Size(750, 35),
                    Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                    ForeColor = Color.Navy
                };

                // Display the food description.
                Label descriptionLabel = new Label
                {
                    Text = food.Description,
                    Location = new Point(30, 55),
                    Size = new Size(850, 30),
                    Font = new Font("Segoe UI", 10F),
                    ForeColor = Color.DimGray
                };

                // Display the food price.
                Label priceLabel = new Label
                {
                    Text = "₱" + food.Price.ToString("N2"),
                    Location = new Point(30, 95),
                    Size = new Size(200, 35),
                    Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                    ForeColor = Color.Navy
                };

                // Create the Add button.
                Button addButton = new Button
                {
                    Text = "+",
                    Location = new Point(1060, 48),
                    Size = new Size(45, 45),
                    BackColor = Color.Navy,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    Tag = food.FoodID
                };

                // Remove the default button border.
                addButton.FlatAppearance.BorderSize = 0;

                // Connect the button to the existing database-driven cart method.
                addButton.Click += (sender, e) =>
                {
                    AddFoodToCart(addButton);
                };

                // Add the labels and button to the food card.
                foodCard.Controls.Add(nameLabel);
                foodCard.Controls.Add(descriptionLabel);
                foodCard.Controls.Add(priceLabel);
                foodCard.Controls.Add(addButton);

                // Add the completed card to the scrollable container.
                foodListPanel.Controls.Add(foodCard);
            }
        }


        private void InitializeDynamicFoodPanel()
        {
            // Create a scrollable container for all database food cards.
            foodListPanel = new FlowLayoutPanel
            {
                Name = "foodListPanel",
                Location = new Point(160, 205),
                Size = new Size(1200, 850),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(10),
                BackColor = this.BackColor
            };

            // Hide the eight old fixed food cards.
            // ingnore this hided lang yung mga panel
            pnlFood1.Visible = false;
            pnlFood2.Visible = false;
            pnlFood3.Visible = false;
            pnlFood4.Visible = false;
            pnlFood5.Visible = false;
            guna2Panel8.Visible = false;
            guna2Panel9.Visible = false;
            guna2Panel10.Visible = false;

            // Add the new food container to the UserControl.
            this.Controls.Add(foodListPanel);

            // Keep the food container above the hidden old cards.
            foodListPanel.BringToFront();
        }


        // Retrieves available food items from the FOOD table.
        private void LoadFoodMenu()
        {
            // Select the food information needed by the Room Service page.
            string query = @"
                SELECT
                    FoodID,
                    FoodName,
                    Description,
                    Price,
                    Category,
                    IsAvailable
                FROM dbo.FOOD
                WHERE IsAvailable = 1
                ORDER BY FoodID;";

            try
            {
                // Clear the previous menu records.
                foodMenuItems.Clear();

                // Connect to the database.
                using (SqlConnection connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    using (SqlCommand command = new SqlCommand(query, connection))
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        // Read every available food record.
                        while (reader.Read())
                        {
                            FoodMenuItem food = new FoodMenuItem
                            {
                                FoodID = Convert.ToInt32(reader["FoodID"]),
                                FoodName = reader["FoodName"].ToString(),
                                Description = reader["Description"].ToString(),
                                Price = Convert.ToDecimal(reader["Price"]),
                                Category = reader["Category"].ToString(),
                                IsAvailable = Convert.ToBoolean(reader["IsAvailable"])
                            };

                            // Store the retrieved food item.
                            foodMenuItems.Add(food);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to load food items from the database.\n" + ex.Message,
                    "Food Menu Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }


        // Checks whether the customer currently has an active hotel reservation.
        public bool CheckActiveReservation()
        {
            // SQL query to find an active reservation for this customer.
            string query = @"
                SELECT TOP 1 ReservationID
                FROM dbo.RESERVATION
                WHERE CustomerID = @CustomerID
                    AND Status = 'Confirmed'
                    AND CheckInDate <= CAST(GETDATE() AS DATE)
                    AND CheckOutDate > CAST(GETDATE() AS DATE)
                ORDER BY CheckInDate DESC;";

            try
            {
                // Get a connection using the existing database helper.
                using (SqlConnection connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Prepare the SQL command.
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        // Pass the authenticated customer's ID safely.
                        command.Parameters.AddWithValue(
                            "@CustomerID",
                            AuthenticatedCustomerID
                        );

                        // Retrieve the matching reservation ID.
                        object result = command.ExecuteScalar();

                        // No active reservation was found.
                        if (result == null || result == DBNull.Value)
                        {
                            ActiveReservationID = 0;
                            return false;
                        }

                        // Save the active reservation ID.
                        ActiveReservationID = Convert.ToInt32(result);

                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to check your active reservation.\n" + ex.Message,
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );

                ActiveReservationID = 0;
                return false;
            }
        }


        private void FilterFood(string category)
        {
            // Check every dynamically generated food card.
            foreach (Control control in foodListPanel.Controls)
            {
                // Retrieve the category stored in the card's Tag.
                string foodCategory = control.Tag?.ToString();

                // Show all cards or only cards matching the selected category.
                bool shouldShow =
                    category == "All" ||
                    string.Equals(
                        foodCategory,
                        category,
                        StringComparison.OrdinalIgnoreCase
                    );

                control.Visible = shouldShow;
            }
        }


        // Adds a food item to the cart or increases its quantity
        // if the same food item has already been selected.
        private void AddToCart(int foodID, string foodName, decimal price)
        {
            // Check whether this food item already exists in the cart.
            CartItem existingItem = cartItems.FirstOrDefault(
                item => item.FoodID == foodID
            );

            if (existingItem != null)
            {
                // Increase the quantity if the item is already in the cart.
                existingItem.Quantity++;
            }
            else
            {
                // Create a new cart item if it has not been selected yet.
                CartItem newItem = new CartItem
                {
                    FoodID = foodID,
                    FoodName = foodName,
                    Price = price,
                    Quantity = 1
                };

                // Add the new item to the cart collection.
                cartItems.Add(newItem);
            }

            // Refresh the visible cart after updating its data.
            RefreshCartDisplay();
        }


        // Adds a database food record to the cart using its FoodID.
        private void AddFoodToCart(Control addButton)
        {
            // Retrieve the FoodID stored in the button's Tag.
            if (addButton.Tag == null)
                return;

            int foodID = Convert.ToInt32(addButton.Tag);

            // Find the matching food record from the database results.
            FoodMenuItem food = foodMenuItems.FirstOrDefault(
                item => item.FoodID == foodID && item.IsAvailable
            );

            // Stop if the food item is unavailable or not found.
            if (food == null)
            {
                MessageBox.Show(
                    "This food item is currently unavailable.",
                    "Unavailable Food",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );

                return;
            }

            // Add the actual database name and price to the cart.
            AddToCart(food.FoodID, food.FoodName, food.Price);
        }


        // Refreshes the visible cart whenever an item is added or changed.
        private void RefreshCartDisplay()
        {
            // Remove the previous cart item displays.
            cartItemsPanel.Controls.Clear();

            // Hide the empty cart message and image when items exist.
            bool isCartEmpty = cartItems.Count == 0;

            guna2HtmlLabel4.Visible = isCartEmpty;
            guna2PictureBox5.Visible = isCartEmpty;

            // Display each item currently stored in the cart.
            foreach (CartItem item in cartItems)
            {
                // Create a panel to hold the food name and quantity buttons.
                Panel itemPanel = new Panel();

                itemPanel.Size = new Size(350, 75);
                itemPanel.Margin = new Padding(5);
                itemPanel.BackColor = Color.White;

                // Create a label for the food item's information.
                Label itemLabel = new Label();

                itemLabel.AutoSize = false;
                itemLabel.Location = new Point(5, 5);
                itemLabel.Size = new Size(230, 60);
                itemLabel.Font = new Font("Segoe UI", 9, FontStyle.Regular);
                itemLabel.ForeColor = Color.Navy;

                // Show the name, quantity, and subtotal.
                itemLabel.Text =
                    item.FoodName + "\n" +
                    "₱" + item.Price.ToString("N2") +
                    " x " + item.Quantity +
                    " = ₱" + item.Subtotal.ToString("N2");

                // Create the minus button.
                Button btnMinus = new Button();

                btnMinus.Text = "-";
                btnMinus.Size = new Size(30, 30);
                btnMinus.Location = new Point(245, 10);
                btnMinus.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                btnMinus.ForeColor = Color.White;
                btnMinus.BackColor = Color.Navy;
                btnMinus.FlatStyle = FlatStyle.Flat;

                // Decrease this item's quantity when clicked.
                btnMinus.Click += (sender, e) =>
                {
                    item.Quantity--;

                    // Remove the item if its quantity reaches zero.
                    if (item.Quantity <= 0)
                    {
                        cartItems.Remove(item);
                    }

                    // Refresh the cart after changing the quantity.
                    RefreshCartDisplay();
                };

                // Create the plus button.
                Button btnPlus = new Button();

                btnPlus.Text = "+";
                btnPlus.Size = new Size(30, 30);
                btnPlus.Location = new Point(285, 10);
                btnPlus.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                btnPlus.ForeColor = Color.White;
                btnPlus.BackColor = Color.Navy;
                btnPlus.FlatStyle = FlatStyle.Flat;

                // Increase this item's quantity when clicked.
                btnPlus.Click += (sender, e) =>
                {
                    item.Quantity++;

                    // Refresh the cart after changing the quantity.
                    RefreshCartDisplay();
                };

                // Add the controls to the individual food item panel.
                itemPanel.Controls.Add(itemLabel);
                itemPanel.Controls.Add(btnMinus);
                itemPanel.Controls.Add(btnPlus);

                // Add the food item panel to the cart display.
                cartItemsPanel.Controls.Add(itemPanel);
            }

            // Calculate the subtotal of all food items in the cart.
            decimal cartSubtotal = cartItems.Sum(item => item.Subtotal);

            // Display the calculated subtotal.
            lblCartSubtotal.Text =
                "Subtotal: ₱" + cartSubtotal.ToString("N2");

            // Display the final amount to be paid.
            lblCartTotal.Text =
                "Total: ₱" + cartSubtotal.ToString("N2");
        }



        private void guna2HtmlLabel1_Click(object sender, EventArgs e)
        {

        }



        private void btnAllitems_Click(object sender, EventArgs e)
        {
            // Display all food items.
            FilterFood("All");
        }

        private void btnBreakfast_Click(object sender, EventArgs e)
        {
            // Display breakfast items only.
            FilterFood("Breakfast");
        }

        private void btnMains_Click(object sender, EventArgs e)
        {
            // Display main items only.
            FilterFood("Mains");
        }

        private void btnDesserts_Click(object sender, EventArgs e)
        {
            // Display desserts items only.
            FilterFood("Desserts");
        }

        private void btnDrinks_Click(object sender, EventArgs e)
        {
            // Display drinks items only.
            FilterFood("Drinks");
        }



        private void btnAdd1_Click(object sender, EventArgs e)
        {
            AddFoodToCart(btnAdd1);
        }

        private void btnAdd2_Click(object sender, EventArgs e)
        {
            AddFoodToCart(btnAdd2);
        }

        private void btnAdd3_Click(object sender, EventArgs e)
        {
            AddFoodToCart(btnAdd3);
        }

        private void btnAdd4_Click(object sender, EventArgs e)
        {
            AddFoodToCart(btnAdd4);
        }

        private void btnAdd5_Click(object sender, EventArgs e)
        {
            AddFoodToCart(btnAdd5);
        }

        private void guna2Button10_Click(object sender, EventArgs e)
        {
            AddFoodToCart(guna2Button10);

        }

        private void guna2Button12_Click(object sender, EventArgs e)
        {
            AddFoodToCart(guna2Button12);

        }

        private void guna2Button13_Click(object sender, EventArgs e)
        {
            AddFoodToCart(guna2Button13);

        }


        // Saves the customer's food order and all its items to the database.
        private bool SaveFoodOrder()
        {
            // Calculate the total amount of all items in the cart.
            decimal totalAmount = cartItems.Sum(item => item.Subtotal);

            // SQL query to create the main food order.
            string orderQuery = @"
                INSERT INTO dbo.FOOD_ORDER
                    (ReservationID, OrderDate, Status, TotalAmount)
                VALUES
                    (@ReservationID, CAST(GETDATE() AS DATE), @Status, @TotalAmount);

                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            // SQL query to save each item belonging to the order.
            string itemQuery = @"
                INSERT INTO dbo.FOOD_ORDER_ITEM
                    (OrderID, FoodID, Quantity, UnitPrice)
                VALUES
                    (@OrderID, @FoodID, @Quantity, @UnitPrice);";

            try
            {
                // Open the database connection.
                using (SqlConnection connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Start a transaction so all records save together.
                    using (SqlTransaction transaction = connection.BeginTransaction())
                    {
                        try
                        {
                            // Check whether every food item in the cart is still available.
                            foreach (CartItem item in cartItems)
                            {
                                string availabilityQuery = @"
                                    SELECT IsAvailable
                                    FROM dbo.FOOD WITH (UPDLOCK, HOLDLOCK)
                                    WHERE FoodID = @FoodID;";

                                using (SqlCommand availabilityCommand =
                                    new SqlCommand(availabilityQuery, connection, transaction))
                                {
                                    availabilityCommand.Parameters.AddWithValue(
                                        "@FoodID", item.FoodID);

                                    object result = availabilityCommand.ExecuteScalar();

                                    // Stop the order if the food no longer exists or is unavailable.
                                    if (result == null ||
                                        result == DBNull.Value ||
                                        !Convert.ToBoolean(result))
                                    {
                                        // Cancel the transaction so no order is saved.
                                        transaction.Rollback();

                                        MessageBox.Show(
                                            item.FoodName + " is no longer available. Please remove it from your cart.",
                                            "Unavailable Food",
                                            MessageBoxButtons.OK,
                                            MessageBoxIcon.Warning
                                        );

                                        return false;
                                    }
                                }
                            }

                            // Continue saving the order only if all food items are available.
                            int orderID;

                            // Insert the main food order.
                            using (SqlCommand orderCommand =
                                new SqlCommand(orderQuery, connection, transaction))
                            {
                                orderCommand.Parameters.AddWithValue(
                                    "@ReservationID", ActiveReservationID);

                                orderCommand.Parameters.AddWithValue(
                                    "@Status", "Pending");

                                orderCommand.Parameters.AddWithValue(
                                    "@TotalAmount", totalAmount);

                                // Retrieve the newly generated OrderID.
                                orderID = (int)orderCommand.ExecuteScalar();
                            }

                            // Insert every item currently in the cart.
                            foreach (CartItem item in cartItems)
                            {
                                using (SqlCommand itemCommand =
                                    new SqlCommand(itemQuery, connection, transaction))
                                {
                                    itemCommand.Parameters.AddWithValue("@OrderID", orderID);
                                    itemCommand.Parameters.AddWithValue("@FoodID", item.FoodID);
                                    itemCommand.Parameters.AddWithValue("@Quantity", item.Quantity);
                                    itemCommand.Parameters.AddWithValue("@UnitPrice", item.Price);

                                    itemCommand.ExecuteNonQuery();
                                }
                            }

                            // Commit after the order and all its items are saved.
                            transaction.Commit();

                            // Store the generated OrderID for the confirmation display.
                            LastSavedOrderID = orderID;

                            return true;
                        }
                        catch
                        {
                            // Undo all database changes if any insertion fails.
                            transaction.Rollback();

                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to save your food order.\n" + ex.Message,
                    "Order Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );

                return false;
            }
        }


        private void btnConfrimOrder_Click(object sender, EventArgs e)
        {
            // Prevent the customer from confirming an empty cart.
            if (cartItems.Count == 0)
            {
                MessageBox.Show(
                    "Your cart is empty. Please add food items before confirming your order.",
                    "Empty Cart",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );

                return;
            }

            // Verify that the customer still has an active reservation.
            if (!CheckActiveReservation())
            {
                MessageBox.Show(
                    "Your reservation is no longer active. You cannot place a Room Service order.",
                    "Active Reservation Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );

                return;
            }

            // Save the food order and its items to SQL Server.
            if (SaveFoodOrder())
            {
                MessageBox.Show(
                    "Your food order has been successfully placed!\n\n" +
                    "Order ID: " + LastSavedOrderID + "\n" +
                    "Reservation ID: " + ActiveReservationID + "\n" +
                    "Total Amount: ₱" + cartItems.Sum(item => item.Subtotal).ToString("N2") + "\n" +
                    "Order Status: Pending",
                    "Order Confirmation",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );

                // Clear the cart after successful database insertion.
                cartItems.Clear();

                // Refresh the cart display.
                RefreshCartDisplay();
            }
        }
    }

    // Represents one food record retrieved from SQL Server.
    public class FoodMenuItem
    {
        public int FoodID { get; set; }

        public string FoodName { get; set; }

        public string Description { get; set; }

        public decimal Price { get; set; }

        public string Category { get; set; }

        public bool IsAvailable { get; set; }
    }

}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
// Allows this UserControl to communicate with SQL Server.
using System.Data.SqlClient;
// Uses the existing database connection configuration.
using GrandSereneHotel.DatabaseAccess;

namespace HotelGrandSerene.CustomerModule.ucCustomerpnl
{
    public partial class ucCustomerReservation : UserControl
    {
        public ucCustomerReservation()
        {
            InitializeComponent();

            // Create the reservations table.
            dgvReservations = new DataGridView();

            // Set the table's position and size.
            dgvReservations.Location = new Point(399, 430);
            dgvReservations.Size = new Size(983, 400);

            // Make the table read-only.
            dgvReservations.ReadOnly = true;

            // Prevent users from adding or deleting rows manually.
            dgvReservations.AllowUserToAddRows = false;
            dgvReservations.AllowUserToDeleteRows = false;

            // Display the column headers.
            dgvReservations.ColumnHeadersVisible = true;

            // Automatically size each column based on its displayed content.
            dgvReservations.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;

            // Prevent users from manually changing column widths.
            dgvReservations.AllowUserToResizeColumns = false;

            // Allow horizontal scrolling when the columns exceed the table width.
            dgvReservations.ScrollBars = ScrollBars.Both;

            // Allow the table to scroll horizontally when needed.
            dgvReservations.AutoSize = false;

            // Allow long column headings to wrap onto multiple lines.
            dgvReservations.ColumnHeadersDefaultCellStyle.WrapMode =
                DataGridViewTriState.True;

            // Give the headers more vertical space.
            dgvReservations.ColumnHeadersHeight = 55;
            dgvReservations.ColumnHeadersHeightSizeMode =
                DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

            // Modern table appearance.
            dgvReservations.BackgroundColor = Color.White;
            dgvReservations.BorderStyle = BorderStyle.None;
            dgvReservations.GridColor = Color.FromArgb(230, 230, 230);

            // Hide the row selector on the left.
            dgvReservations.RowHeadersVisible = false;

            // Use full-row selection.
            dgvReservations.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            dgvReservations.MultiSelect = false;

            // Style the column headers.
            dgvReservations.EnableHeadersVisualStyles = false;
            dgvReservations.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(12, 8, 105);

            dgvReservations.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvReservations.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);

            // Style the table's content.
            dgvReservations.DefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Regular);

            dgvReservations.DefaultCellStyle.ForeColor =
                Color.FromArgb(45, 45, 45);

            dgvReservations.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(220, 225, 250);

            dgvReservations.DefaultCellStyle.SelectionForeColor =
                Color.FromArgb(20, 20, 20);

            // Alternate row colors.
            dgvReservations.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(245, 247, 255);

            // Add comfortable row spacing.
            dgvReservations.RowTemplate.Height = 38;

            // Create a rounded white container for the reservations table.
            Guna.UI2.WinForms.Guna2Panel reservationPanel =
                new Guna.UI2.WinForms.Guna2Panel();

            // Center the reservations panel horizontally.
            reservationPanel.Location = new Point(
                (this.ClientSize.Width - reservationPanel.Width) / 2,
                515
            );

            // Keep the reservations panel centered when the window resizes.
            this.Resize += (s, e) =>
            {
                reservationPanel.Left =
                    (this.ClientSize.Width - reservationPanel.Width) / 2;
            };

            // Set the container position and size.
            reservationPanel.Size = new Size(1650, 420);

            // Give the container rounded corners.
            reservationPanel.BorderRadius = 20;

            // Set the background color.
            reservationPanel.FillColor = Color.White;

            // Remove the border.
            reservationPanel.BorderThickness = 0;

            // Keep the container behind the table.
            reservationPanel.Controls.Add(dgvReservations);

            // Position the table inside the rounded container.
            dgvReservations.Location = new Point(15, 15);
            dgvReservations.Size = new Size(1620, 390);
            dgvReservations.Anchor =
                AnchorStyles.Top | AnchorStyles.Bottom |
                AnchorStyles.Left | AnchorStyles.Right;

            // Add the rounded container to the UserControl.
            this.Controls.Add(reservationPanel);
        } // ignore this guys lol

        // this where it start one upon a time

        // Stores the ID of the currently logged-in customer.
        private int currentCustomerID = 0;

        // Displays the logged-in customer's reservations.
        private DataGridView dgvReservations;

        
        // Receives the logged-in customer's ID and loads their reservations.
        public void LoadReservations(int customerID, string confirmationCode = null, string fullName = null)
        {
            currentCustomerID = customerID;

            // Stop if no customer is logged in.
            if (currentCustomerID <= 0)
            {
                MessageBox.Show("Please log in to view your reservations.");
                return;
            }

            try
            {
                // SQL query for the customer's reservations help with EDITH DB so hard
                string query = @"
                    SELECT
                        R.ConfirmationCode AS [Confirmation Code],
                        R.ReservationDate AS [Reservation Date],
                        C.FirstName + ' ' + C.LastName AS [Customer Name],
                        RT.TypeName AS [Room Type],
                        RM.RoomNumber AS [Room Number],
                        R.CheckInDate AS [Check-In],
                        R.CheckOutDate AS [Check-Out],
                        R.NumberOfGuests AS [Guests],
                        R.Status AS [Reservation Status],
                        P.Amount AS [Amount Paid],
                        P.PaymentMethod AS [Payment Method],
                        P.PaymentStatus AS [Payment Status],
                        P.PaymentType AS [Payment Type]

                    FROM dbo.RESERVATION R

                    INNER JOIN dbo.CUSTOMER C
                        ON R.CustomerID = C.CustomerID

                    INNER JOIN dbo.ROOM RM
                        ON R.RoomID = RM.RoomID

                    INNER JOIN dbo.ROOM_TYPE RT
                        ON RM.RoomTypeID = RT.RoomTypeID

                    LEFT JOIN dbo.PAYMENT P
                        ON R.ReservationID = P.ReservationID

                    WHERE R.CustomerID = @CustomerID
                        AND (@ConfirmationCode IS NULL
                            OR REPLACE(REPLACE(R.ConfirmationCode, '-', ''), ' ', '') =
                            REPLACE(REPLACE(@ConfirmationCode, '-', ''), ' ', ''))
                        AND (@FullName IS NULL
                            OR C.FirstName + ' ' + C.LastName LIKE '%' + @FullName + '%')

                    ORDER BY R.ReservationDate DESC";

                // Open the database connection.
                using (SqlConnection connection = DatabaseHelper.GetConnection())
                {
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        // Only retrieve reservations belonging to this customer.
                        command.Parameters.Add("@CustomerID", SqlDbType.Int)
                            .Value = currentCustomerID;

                        // Filter by confirmation code when provided.
                        command.Parameters.Add("@ConfirmationCode", SqlDbType.VarChar, 20)
                            .Value = string.IsNullOrWhiteSpace(confirmationCode)
                                ? (object)DBNull.Value
                                : confirmationCode;

                        // Filter by customer name when provided.
                        command.Parameters.Add("@FullName", SqlDbType.VarChar, 200)
                            .Value = string.IsNullOrWhiteSpace(fullName)
                                ? (object)DBNull.Value
                                : fullName;

                        // Load the query results into a DataTable.
                        using (SqlDataAdapter adapter = new SqlDataAdapter(command))
                        {
                            DataTable reservationTable = new DataTable();

                            adapter.Fill(reservationTable);

                            // Display the results in the reservations table.
                            dgvReservations.DataSource = reservationTable;
                            // Recalculate column widths after loading the records.
                            dgvReservations.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to load reservations: " + ex.Message
                );
            }
        }


        private void btnFindBooking_Click(object sender, EventArgs e)
        {
            // Get the confirmation code entered by the customer.
            string confirmationCode = guna2TextBox2.Text.Trim();

            // Get the full name entered by the customer.
            string fullName = guna2TextBox1.Text.Trim();

            // Reload reservations using the search values.
            LoadReservations(currentCustomerID, confirmationCode, fullName);

            // Show a message if no matching reservations are found.
            if (dgvReservations.Rows.Count == 0)
            {
                MessageBox.Show(
                    "No matching reservations found.",
                    "Search Results",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
        }
    }
}

using GrandSereneHotel.DatabaseAccess; // Allows this UserControl to access the existing DatabaseHelper class.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient; // Provides SQL Server database connection and command classes.
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace HotelGrandSerene.CustomerModule.ucCustomerpnl
{
    public partial class ucRoomSelectionPage : UserControl
    {
        private DateTime selectedCheckInDate; // Stores the check-in date received from the customer booking page. (for the room selection page)
        private DateTime selectedCheckOutDate; // Stores the check-out date received from the customer booking page
        public int TotalGuests => selectedAdultsCount + selectedChildrenCount; // Provides the total number of guests for the reservation.
        private int selectedRoomsCount; // Stores the number of rooms requested by the customer.        
        private int selectedAdultsCount; // Stores the number of adults.      
        private int selectedChildrenCount; // Stores the number of children.
        private bool isAddingAnotherRoom = false; // determine if adding a room
        private FlowLayoutPanel roomCardsPanel; // Holds dynamically generated room cards.
        // Provides access to the customer's selected check-in date.
        public DateTime CheckInDate => selectedCheckInDate;// (this is for the button select this room)
        // Provides access to the customer's selected check-out date.
        public DateTime CheckOutDate => selectedCheckOutDate; // (this is for the button select this room)
        // Stores all physical rooms selected by the customer. (this is for the button select this room)
        public List<SelectedRoomInfo> SelectedRooms { get; private set; } = new List<SelectedRoomInfo>();

        public event EventHandler RoomSelected;// Notifies the main form when a room is selected. (this is for the button select this room)

        public ucRoomSelectionPage()
        {
            InitializeComponent();

            // Hide the four original Designer room cards.
            // Room cards will now be generated dynamically from the database.
            PnlFirstRoom.Visible = false;
            PnlSecondRoom.Visible = false;
            PnlThirdRoom.Visible = false;
            PnlFourthRoom.Visible = false;

            // Prepare the container that will hold dynamically generated room cards.
            InitializeRoomCardsPanel();
        }



        // Creates the container for dynamically generated room cards.
        private void InitializeRoomCardsPanel()
        {
            // Allow the entire Room Selection page to scroll.
            this.AutoScroll = true;

            // Create a container that automatically grows as cards are added.
            roomCardsPanel = new FlowLayoutPanel
            {
                Name = "roomCardsPanel",

                // Position the cards below the booking summary.
                Location = new Point(116, 465),

                // Keep enough width for two cards per row.
                Size = new Size(1535, 0),

                // Automatically adjust the height based on the cards.
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,

                // Keep the width fixed but allow unlimited height.
                MinimumSize = new Size(1535, 0),
                MaximumSize = new Size(1535, 0),

                AutoScroll = false,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Padding = new Padding(10),
                BackColor = Color.Transparent
            };

            // Add the dynamic container to the page.
            this.Controls.Add(roomCardsPanel);

            roomCardsPanel.BringToFront();
        }



        // Called by frmCustomerModule when the customer clicks
        public void PrepareToAddAnotherRoom() // the (Add another room button) in checkout
        {
            // Enable the mode for selecting exactly one additional room.
            isAddingAnotherRoom = true;
        }

        // This method receives and displays the booking information from the previous page.
        public void SetBookingDetails(DateTime checkIn,DateTime checkOut,int rooms, int adults, int children)
        {
            // Save the received booking dates for the database query. (for the variable at the top)
            selectedCheckInDate = checkIn;
            selectedCheckOutDate = checkOut;
            // Save the requested room and guest counts. (for the variable at the top)
            selectedRoomsCount = rooms;
            selectedAdultsCount = adults;
            selectedChildrenCount = children;

            // Calculate the number of nights between the selected dates.
            int numberOfNights = (checkOut - checkIn).Days;

            // Display the check-in date.
            lblDate1.Text = checkIn.ToString("MMMM dd, yyyy");

            // Display the check-out date.
            lblDate2.Text = checkOut.ToString("MMMM dd, yyyy");

            // Display the calculated number of nights.
            lblNumber.Text = $"{numberOfNights} Nights";

            // Calculate the total number of guests.
            int totalGuests = adults + children;

            // Display the room and guest summary.
            lblPersons.Text =
                $"{rooms} Room{(rooms > 1 ? "s" : "")}, " +
                $"{totalGuests} Guest{(totalGuests > 1 ? "s" : "")}";

            // Load room types that have available physical rooms.
            LoadAvailableRooms();
        }

        // Retrieves room types that have available physical rooms for the selected dates.
        private void LoadAvailableRooms() // this is a loading methode this is that methode for room avail room type(for the room selection page)
        {
            // SQL query retrieves room types with at least one available physical room.
            string query = @"
            SELECT
                RT.RoomTypeID,
                RT.TypeName,
                RT.Description,
                RT.Capacity,
                RT.PricePerNight,
                RT.ImagePath,
                COUNT(R.RoomID) AS AvailableRoomCount

            FROM dbo.ROOM AS R

            INNER JOIN dbo.ROOM_TYPE AS RT
                ON R.RoomTypeID = RT.RoomTypeID

            WHERE R.Status = 'Available'

            -- Exclude rooms with overlapping confirmed reservations.
            AND NOT EXISTS
            (
                SELECT 1
                FROM dbo.RESERVATION AS RES
                WHERE RES.RoomID = R.RoomID
                    AND RES.Status IN ('Pending', 'Confirmed')
                    AND RES.CheckInDate < @CheckOutDate
                    AND RES.CheckOutDate > @CheckInDate
            )

            -- Exclude rooms with overlapping temporary holds.
            AND NOT EXISTS
            (
                SELECT 1
                FROM dbo.TEMP_RESERVATION_HOLD AS H
                WHERE H.RoomID = R.RoomID
                    AND H.CheckInDate < @CheckOutDate
                    AND H.CheckOutDate > @CheckInDate
            )

            -- Group physical rooms by their room type.
            GROUP BY
                RT.RoomTypeID,
                RT.TypeName,
                RT.Description,
                RT.Capacity,
                RT.PricePerNight,
                RT.ImagePath;";

            try
            {
                // Create a connection using the existing DatabaseHelper.
                using (SqlConnection connection = DatabaseHelper.GetConnection())
                {
                    // Create a SQL command using the query and database connection.
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        // Pass the customer's check-in date to SQL Server.
                        command.Parameters.AddWithValue(
                            "@CheckInDate", selectedCheckInDate);

                        // Pass the customer's check-out date to SQL Server.
                        command.Parameters.AddWithValue(
                            "@CheckOutDate", selectedCheckOutDate);

                        // Create a DataTable to temporarily store SQL query results.
                        DataTable roomTable = new DataTable();

                        // Create an adapter that executes the query and retrieves results.
                        using (SqlDataAdapter adapter = new SqlDataAdapter(command))
                        {
                            // Fill the DataTable with the available room type records.
                            adapter.Fill(roomTable);
                        }

                        // Display the retrieved room types in the existing UI cards.
                        DisplayAvailableRoomCards(roomTable);
                    }
                }
            }
            catch (Exception ex)
            {
                // Display an error if the database loading operation fails.
                MessageBox.Show(
                    "Unable to load available rooms.\n\n" + ex.Message,
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        } // this the end (for the room selection page)

        // Creates and displays room cards based on the room types
        // retrieved from the database.
        private void DisplayAvailableRoomCards(DataTable roomTable)
        {
            // Remove previously generated cards before loading new ones.
            roomCardsPanel.Controls.Clear();

            // Loop through every available room type from the database.
            foreach (DataRow room in roomTable.Rows)
            {
                // Create a new reusable room card.
                ucRoomTypeCard roomCard = new ucRoomTypeCard();

                // Add spacing between room cards.
                roomCard.Margin = new Padding(35, 12, 35, 12);

                // Assign the original image based on the room type.
                // New room types will use PicBox3 as the default image.
                switch (Convert.ToInt32(room["RoomTypeID"]))
                {
                    case 1:
                        roomCard.RoomImage = PicBox2.Image; // Deluxe Room
                        break;

                    case 2:
                        roomCard.RoomImage = PicBox1.Image; // Standard Room
                        break;

                    case 3:
                        roomCard.RoomImage = PicBox3.Image; // Executive Room //hardcode only the imgae
                        break;

                    case 4:
                        roomCard.RoomImage = PicBox4.Image; // Suite Room
                        break;

                    default:
                        roomCard.RoomImage = PicBox3.Image; // Default for new room types
                        break;
                }

                // Store the room type ID for room selection.
                roomCard.RoomTypeID = Convert.ToInt32(room["RoomTypeID"]);

                // Display the room name.
                roomCard.RoomName = room["TypeName"].ToString();

                // Display the room price.
                roomCard.RoomPrice = Convert.ToDecimal(room["PricePerNight"]);

                // Display the room capacity.
                roomCard.RoomDetails =
                    Convert.ToInt32(room["Capacity"]) + " guests";

                // Display the number of available physical rooms.
                int availableRoomCount =
                    Convert.ToInt32(room["AvailableRoomCount"]);

                roomCard.RoomAvailability =
                    $"{availableRoomCount} " +
                    $"room{(availableRoomCount == 1 ? "" : "s")} available";

                // Display the room description.
                roomCard.RoomDescription =
                    room["Description"] == DBNull.Value
                        ? ""
                        : room["Description"].ToString();

                // Listen for clicks on this room card's Select button.
                roomCard.SelectRoomClicked += (sender, e) =>
                {
                    // Select physical rooms using the existing method.
                    SelectRoom(roomCard.RoomTypeID);
                };

                // Add the completed card to the FlowLayoutPanel.
                roomCardsPanel.Controls.Add(roomCard);
            }

            // Recalculate the layout after all room cards have been added.
            roomCardsPanel.PerformLayout();

            // Update the scrollable height of the Room Selection page.
            // This allows customers to scroll down when more room types are added.
            this.AutoScrollMinSize = new Size(
                0,
                roomCardsPanel.Bottom + 30
            );
        }


       



        // Retrieves multiple available physical rooms based on the selected room type and booking dates.
        private void SelectRoom(int roomTypeID) // this is (for button select this room)
        {
            // SQL query retrieves the requested number of available physical rooms.
            string query = @"
            SELECT
                R.RoomID,
                R.RoomNumber,
                RT.TypeName,
                RT.PricePerNight
            FROM dbo.ROOM AS R
            INNER JOIN dbo.ROOM_TYPE AS RT
                ON R.RoomTypeID = RT.RoomTypeID
            WHERE R.RoomTypeID = @RoomTypeID
                AND R.Status = 'Available'

            -- Exclude rooms with overlapping confirmed reservations.
            AND NOT EXISTS
            (
                SELECT 1
                FROM dbo.RESERVATION AS RES
                WHERE RES.RoomID = R.RoomID
                    AND RES.Status IN ('Pending', 'Confirmed')
                    AND RES.CheckInDate < @CheckOutDate
                    AND RES.CheckOutDate > @CheckInDate
            )

            -- Exclude rooms with overlapping temporary holds.
            AND NOT EXISTS
            (
                SELECT 1
                FROM dbo.TEMP_RESERVATION_HOLD AS H
                WHERE H.RoomID = R.RoomID
                    AND H.CheckInDate < @CheckOutDate
                    AND H.CheckOutDate > @CheckInDate
            )
            ORDER BY R.RoomID;";

            try
            {
                // Create a temporary list to store the rooms retrieved from SQL Server.
                List<SelectedRoomInfo> availableRooms = new List<SelectedRoomInfo>();

                int roomsToSelect = isAddingAnotherRoom ? 1 : selectedRoomsCount;// Determine how many rooms the customer wants to select.

                // Create a database connection using DatabaseHelper.
                using (SqlConnection connection = DatabaseHelper.GetConnection())
                {
                    // Create a SQL command using the query and connection.
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        // Pass the requested number of rooms.
                        command.Parameters.Add("@RoomsCount", SqlDbType.Int).Value =
                            selectedRoomsCount;

                        // Pass the selected room type ID.
                        command.Parameters.Add("@RoomTypeID", SqlDbType.Int).Value =
                            roomTypeID;

                        // Pass the customer's check-in date.
                        command.Parameters.Add("@CheckInDate", SqlDbType.Date).Value =
                            selectedCheckInDate.Date;

                        // Pass the customer's check-out date.
                        command.Parameters.Add("@CheckOutDate", SqlDbType.Date).Value =
                            selectedCheckOutDate.Date;

                        // Open the database connection.
                        connection.Open();

                        // Execute the query and read the returned room records.
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            // Read every available room returned by SQL Server.
                            while (reader.Read())
                            {
                                // Retrieve the physical room ID.
                                int roomID = Convert.ToInt32(reader["RoomID"]);

                                // Check whether this room was already selected.
                                bool alreadySelected = SelectedRooms.Any(
                                    existingRoom => existingRoom.RoomID == roomID
                                );

                                // Skip rooms that are already in the customer's selection.
                                if (alreadySelected)
                                {
                                    continue;
                                }

                                // Create an object containing the physical room information.
                                SelectedRoomInfo room = new SelectedRoomInfo();

                                // Store the physical room ID.
                                room.RoomID = roomID;

                                // Store the actual room number.
                                room.RoomNumber = reader["RoomNumber"].ToString();

                                // Store the room type name.
                                room.RoomName = reader["TypeName"].ToString();

                                // Store the actual price per night.
                                room.PricePerNight = Convert.ToDecimal(
                                    reader["PricePerNight"]
                                );

                                // Add the room to the temporary selection list.
                                availableRooms.Add(room);

                                // Stop once we have retrieved the required number of rooms.
                                if (availableRooms.Count >= roomsToSelect)
                                {
                                    break;
                                }
                            }
                        }
                    }
                }

                // Check whether enough physical rooms were found.
                if (availableRooms.Count < roomsToSelect)
                {
                    // Inform the customer that there are not enough available rooms.
                    MessageBox.Show($"Only {availableRooms.Count} additional room(s) are available.",
                        "Not Enough Rooms",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    // Refresh the room availability displayed on the page.
                    LoadAvailableRooms();

                    return;
                }

                
                // Add the newly selected rooms to the existing collection.
                // Previously selected rooms will remain in the list.
                SelectedRooms.AddRange(availableRooms);

                // Turn off Add Another Room mode after a successful selection.
                isAddingAnotherRoom = false;

                // Notify frmCustomerModule that room selection is complete.
                RoomSelected?.Invoke(this, EventArgs.Empty);

            }
            catch (Exception ex)
            {
                // Display an error if the room selection fails.
                MessageBox.Show(
                    "Unable to select rooms.\n\n" + ex.Message,
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }




        private void ucRoomSelectionPage_Load(object sender, EventArgs e)
        {

        }

        private void guna2ComboBox4_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void frmRoomSelection_Load(object sender, EventArgs e)
        {

        }

        private void guna2HtmlLabel8_Click(object sender, EventArgs e)
        {

        }

        private void lblDescrip13_Click(object sender, EventArgs e)
        {

        }

        private void lblDate2_Click(object sender, EventArgs e)
        {

        }

        
    }

    // Stores the information of one selected physical room.
    public class SelectedRoomInfo
    {
        // Stores the unique ID of the physical room.
        public int RoomID { get; set; }

        // Stores the room number.
        public string RoomNumber { get; set; }

        // Stores the room type name.
        public string RoomName { get; set; }

        // Stores the price per night.
        public decimal PricePerNight { get; set; }
    }

}

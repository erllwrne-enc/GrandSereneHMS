using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HotelGrandSerene.CustomerModule.ucCustomerpnl
{
    public partial class ucRoomTypeCard : UserControl
    {
        // Stores the unique RoomTypeID from the ROOM_TYPE table.
        // This identifies which room type this card represents.
        public int RoomTypeID { get; set; }


        // Gets or sets the room name displayed on the card.
        // The get returns the current label text.
        // The set updates the label with the new room name.
        public string RoomName
        {
            get { return lblRoomName.Text; }
            set { lblRoomName.Text = value; }
        }


        // Gets or sets the room price displayed on the card.
        // The get converts the displayed price into a decimal.
        // The set formats the price with the Philippine peso symbol.
        public decimal RoomPrice
        {
            get
            {
                decimal price;

                decimal.TryParse(
                    lblRoomPrice.Text.Replace("₱", "").Replace(",", ""),
                    out price
                );

                return price;
            }
            set
            {
                lblRoomPrice.Text = "₱" + value.ToString("N2");
            }
        }


        // Gets or sets the room capacity and bed information.
        // Example: "32 m² · 1 king bed".
        public string RoomDetails
        {
            get { return lblRoomDetails.Text; }
            set { lblRoomDetails.Text = value; }
        }


        // Gets or sets the number of available rooms.
        // Example: "5 rooms available".
        public string RoomAvailability
        {
            get { return lblRoomAvailability.Text; }
            set { lblRoomAvailability.Text = value; }
        }


        // Gets or sets the room description displayed on the card.
        public string RoomDescription
        {
            get { return lblRoomDescription.Text; }
            set { lblRoomDescription.Text = value; }
        }


        // Gets or sets the image displayed on the room card.
        // This allows each room type to have a different picture.
        public Image RoomImage
        {
            get
            {
                return picRoomImage.Image;
            }
            set
            {
                picRoomImage.Image = value;
            }
        }


        // Event triggered when the customer clicks the Select Room button.
        // Allows the parent control to receive the click notification.
        public event EventHandler SelectRoomClicked;


        public ucRoomTypeCard()
        {
            InitializeComponent();
        }

        private void btnSelectRoom_Click(object sender, EventArgs e)
        {
            // Notify the parent control that this room was selected.
            SelectRoomClicked?.Invoke(this, EventArgs.Empty);
        }
    }
}

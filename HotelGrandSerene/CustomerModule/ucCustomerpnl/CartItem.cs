using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HotelGrandSerene.CustomerModule.ucCustomerpnl
{
    internal class CartItem
    {
        // Stores the unique ID of the food item.
        // This will help us identify menu items later.
        public int FoodID { get; set; }

        // Stores the name of the selected food item.
        public string FoodName { get; set; }

        // Stores the price of one serving of the food item.
        public decimal Price { get; set; }

        // Stores how many servings the customer ordered.
        public int Quantity { get; set; }

        // Calculates the total price of this item.
        // Example: ₱265 x 2 servings = ₱530.
        public decimal Subtotal
        {
            get
            {
                return Price * Quantity;
            }
        }
    }
}

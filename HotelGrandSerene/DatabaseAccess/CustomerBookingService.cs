// Everything the "customer module -> staff notification" idea needs from the database:
//   * CreateBooking : saves a booking made in the CUSTOMER module (status 'Pending')
//   * CountPending  : how many customer bookings still wait for staff (the bell's number)
//   * GetPending    : the list shown when staff click the bell
//   * Decide        : staff Confirm or Decline a customer booking
//
// Needs the BookingSource column from 06_customer_bookings.sql.
// Card numbers / CVV are NEVER stored - only the payment method name and the amount.

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace GrandSereneHotel.DatabaseAccess
{
    public class CustomerBookingRequest
    {
        public string FirstName = "";
        public string LastName = "";
        public string Email = "";
        public string Phone = "";
        public string Address = "";
        public List<int> RoomIds = new List<int>();
        public DateTime CheckIn;
        public DateTime CheckOut;
        public int TotalGuests = 1;
        public string PaymentMethod = "";   // e.g. "Credit/Debit Card" (name only!)
        public decimal DepositPaid;         // amount paid online right now
    }

    // One row = one customer booking (a booking of 2 rooms is still ONE row)
    public class PendingBooking
    {
        public int CustomerId;
        public string Codes = "";           // e.g. "R-10005, R-10006"
        public string GuestName = "";
        public string Phone = "";
        public string Email = "";
        public string Rooms = "";           // e.g. "101 Standard, 201 Deluxe"
        public DateTime CheckIn;
        public DateTime CheckOut;
        public decimal Total;
        public decimal Paid;
        public DateTime BookedOn;
    }

    public static class CustomerBookingService
    {
        public const string SourceCustomer = "Customer";

        // Returns null on success (reservationIds filled), otherwise a message for the customer.
        public static string CreateBooking(CustomerBookingRequest req, out List<int> reservationIds)
        {
            reservationIds = new List<int>();

            if (req.RoomIds.Count == 0) return "No rooms were selected.";
            if (req.CheckOut.Date <= req.CheckIn.Date) return "The check-out date must be after the check-in date.";

            try
            {
                using (SqlConnection conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1. Make sure nobody took these rooms in the meantime
                            foreach (int roomId in req.RoomIds)
                            {
                                using (SqlCommand cmd = new SqlCommand(@"
                                    SELECT COUNT(*) FROM RESERVATION WITH (UPDLOCK, HOLDLOCK)
                                    WHERE RoomID = @R AND Status NOT IN ('Cancelled', 'Checked-Out')
                                      AND CheckInDate < @Out AND CheckOutDate > @In", conn, tx))
                                {
                                    cmd.Parameters.AddWithValue("@R", roomId);
                                    cmd.Parameters.AddWithValue("@In", req.CheckIn.Date);
                                    cmd.Parameters.AddWithValue("@Out", req.CheckOut.Date);
                                    if ((int)cmd.ExecuteScalar() > 0)
                                    {
                                        tx.Rollback();
                                        return "Sorry, one of the selected rooms was just booked by someone else. Please choose your rooms again.";
                                    }
                                }
                            }

                            // 2. The customer
                            int customerId;
                            using (SqlCommand cmd = new SqlCommand(@"
                                INSERT INTO CUSTOMER (FirstName, LastName, ContactNumber, Email, Address)
                                OUTPUT INSERTED.CustomerID
                                VALUES (@First, @Last, @Phone, @Email, @Address)", conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@First", Cap(req.FirstName, 50));
                                cmd.Parameters.AddWithValue("@Last", Cap(req.LastName, 50));
                                cmd.Parameters.AddWithValue("@Phone", Cap(req.Phone, 20));
                                cmd.Parameters.AddWithValue("@Email", Cap(req.Email, 100));
                                cmd.Parameters.AddWithValue("@Address", Cap(req.Address, 255));
                                customerId = (int)cmd.ExecuteScalar();
                            }

                            // 3. One reservation per room (+ the deposit split between them)
                            int rooms = req.RoomIds.Count;
                            int guestsPerRoom = Math.Max(1, (int)Math.Ceiling((double)req.TotalGuests / rooms));
                            decimal share = Math.Round(req.DepositPaid / rooms, 2);
                            decimal remainder = req.DepositPaid - share * rooms;   // pennies left over go to room 1

                            for (int i = 0; i < rooms; i++)
                            {
                                int reservationId;
                                using (SqlCommand cmd = new SqlCommand(@"
                                    INSERT INTO RESERVATION (CustomerID, RoomID, CheckInDate, CheckOutDate, NumberOfGuests, Status, BookingSource)
                                    OUTPUT INSERTED.ReservationID
                                    VALUES (@Cust, @Room, @In, @Out, @Guests, 'Pending', 'Customer')", conn, tx))
                                {
                                    cmd.Parameters.AddWithValue("@Cust", customerId);
                                    cmd.Parameters.AddWithValue("@Room", req.RoomIds[i]);
                                    cmd.Parameters.AddWithValue("@In", req.CheckIn.Date);
                                    cmd.Parameters.AddWithValue("@Out", req.CheckOut.Date);
                                    cmd.Parameters.AddWithValue("@Guests", guestsPerRoom);
                                    reservationId = (int)cmd.ExecuteScalar();
                                }
                                reservationIds.Add(reservationId);

                                decimal amount = share + (i == 0 ? remainder : 0m);
                                if (amount > 0m)   // the database refuses a payment of 0
                                {
                                    // 'Paid' because the online payment is simulated (no real card gateway)
                                    using (SqlCommand cmd = new SqlCommand(@"
                                        INSERT INTO PAYMENT (ReservationID, Amount, PaymentMethod, PaymentStatus, PaymentType)
                                        VALUES (@Res, @Amount, @Method, 'Paid', 'Down Payment')", conn, tx))
                                    {
                                        cmd.Parameters.AddWithValue("@Res", reservationId);
                                        cmd.Parameters.AddWithValue("@Amount", amount);
                                        cmd.Parameters.AddWithValue("@Method", Cap(string.IsNullOrWhiteSpace(req.PaymentMethod) ? "Online" : req.PaymentMethod, 30));
                                        cmd.ExecuteNonQuery();
                                    }
                                }
                            }

                            tx.Commit();
                            return null;
                        }
                        catch
                        {
                            try { tx.Rollback(); } catch { }
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                reservationIds.Clear();
                return "We couldn't save your booking. Please try again.\n\n(" + ex.Message + ")";
            }
        }

        // Number of customer bookings (rooms) still waiting for staff. May throw SqlException.
        public static int CountPending()
        {
            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                // Counts bookings, not rooms: one customer record = one booking
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT COUNT(DISTINCT CustomerID) FROM RESERVATION
                    WHERE BookingSource = 'Customer' AND Status = 'Pending'", conn))
                {
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        // Customer bookings waiting for staff, newest first. May throw SqlException.
        public static List<PendingBooking> GetPending()
        {
            List<PendingBooking> list = new List<PendingBooking>();

            const string sql = @"
                SELECT c.CustomerID,
                       STRING_AGG(CONCAT('R-', r.ReservationID), ', ')                           AS Codes,
                       CONCAT(c.FirstName, ' ', c.LastName)                                       AS GuestName,
                       ISNULL(c.ContactNumber, '')                                                AS Phone,
                       ISNULL(c.Email, '')                                                        AS Email,
                       STRING_AGG(CONCAT(rm.RoomNumber, ' ', REPLACE(rt.TypeName, ' Room', '')), ', ') AS Rooms,
                       MIN(r.CheckInDate)                                                         AS CheckIn,
                       MIN(r.CheckOutDate)                                                        AS CheckOut,
                       SUM(DATEDIFF(DAY, r.CheckInDate, r.CheckOutDate) * rt.PricePerNight)       AS Total,
                       SUM(pay.Paid)                                                              AS Paid,
                       MIN(r.ReservationDate)                                                     AS BookedOn
                FROM RESERVATION r
                JOIN CUSTOMER  c  ON c.CustomerID  = r.CustomerID
                JOIN ROOM      rm ON rm.RoomID     = r.RoomID
                JOIN ROOM_TYPE rt ON rt.RoomTypeID = rm.RoomTypeID
                CROSS APPLY (SELECT ISNULL(SUM(p.Amount), 0) AS Paid
                             FROM PAYMENT p
                             WHERE p.ReservationID = r.ReservationID AND p.PaymentStatus = 'Paid') pay
                WHERE r.BookingSource = 'Customer' AND r.Status = 'Pending'
                GROUP BY c.CustomerID, c.FirstName, c.LastName, c.ContactNumber, c.Email
                ORDER BY MIN(r.ReservationDate) DESC";

            using (SqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new PendingBooking
                        {
                            CustomerId = r.GetInt32(0),
                            Codes = r.GetString(1),
                            GuestName = r.GetString(2),
                            Phone = r.GetString(3),
                            Email = r.GetString(4),
                            Rooms = r.GetString(5),
                            CheckIn = r.GetDateTime(6),
                            CheckOut = r.GetDateTime(7),
                            Total = r.GetDecimal(8),
                            Paid = r.GetDecimal(9),
                            BookedOn = r.GetDateTime(10)
                        });
                    }
                }
            }
            return list;
        }

        // Staff decision on a whole customer booking (all its rooms).
        // confirm = true -> 'Confirmed'.  confirm = false -> 'Cancelled' + the deposit marked 'Refunded'.
        // Returns null on success, otherwise a message.
        public static string Decide(int customerId, bool confirm)
        {
            try
            {
                using (SqlConnection conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        try
                        {
                            int changed;
                            using (SqlCommand cmd = new SqlCommand(@"
                                UPDATE RESERVATION SET Status = @New
                                WHERE CustomerID = @Cust AND BookingSource = 'Customer' AND Status = 'Pending'", conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@New", confirm ? "Confirmed" : "Cancelled");
                                cmd.Parameters.AddWithValue("@Cust", customerId);
                                changed = cmd.ExecuteNonQuery();
                            }

                            if (changed == 0)
                            {
                                tx.Rollback();
                                return "This booking was already handled by someone else.";
                            }

                            if (!confirm)
                            {
                                using (SqlCommand cmd = new SqlCommand(@"
                                    UPDATE PAYMENT SET PaymentStatus = 'Refunded'
                                    WHERE PaymentStatus = 'Paid'
                                      AND ReservationID IN (SELECT ReservationID FROM RESERVATION WHERE CustomerID = @Cust)", conn, tx))
                                {
                                    cmd.Parameters.AddWithValue("@Cust", customerId);
                                    cmd.ExecuteNonQuery();
                                }
                            }

                            tx.Commit();
                            return null;
                        }
                        catch
                        {
                            try { tx.Rollback(); } catch { }
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return "Database error:\n\n" + ex.Message;
            }
        }


        private static string Cap(string s, int max)
        {
            s = (s ?? "").Trim();
            return s.Length <= max ? s : s.Substring(0, max);
        }
    }
}
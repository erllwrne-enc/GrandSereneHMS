-- 06_customer_bookings.sql   (migration 006)
-- Lets the system tell staff bookings apart from bookings made in the customer module.
-- Existing reservations become 'Staff'. Safe to run more than once.
-- Run in SSMS against DB_HMS.
USE [DB_HMS];
GO

IF COL_LENGTH('RESERVATION', 'BookingSource') IS NULL
    ALTER TABLE RESERVATION ADD
        BookingSource VARCHAR(20) NOT NULL
            CONSTRAINT DF_RESERVATION_BookingSource DEFAULT 'Staff';
GO

-- Check: all your old bookings should show as 'Staff'
SELECT BookingSource, COUNT(*) AS Reservations FROM RESERVATION GROUP BY BookingSource;
GO

/* ---------------------------------------------------------------------------
   OPTIONAL TEST (select this block and run it once) - pretends a customer booked
   room 101 online, so you can try the staff notification before the customer
   module saves anything. Delete the test rows afterwards (see the bottom).

DECLARE @c INT, @r INT;
INSERT INTO CUSTOMER (FirstName, LastName, ContactNumber, Email, Address)
VALUES ('Test', 'Customer', '09171234567', 'test@example.com', 'Urdaneta, Pangasinan');
SET @c = SCOPE_IDENTITY();

INSERT INTO RESERVATION (CustomerID, RoomID, CheckInDate, CheckOutDate, NumberOfGuests, Status, BookingSource)
VALUES (@c, (SELECT RoomID FROM ROOM WHERE RoomNumber = '101'),
        CAST(DATEADD(DAY, 1, GETDATE()) AS date), CAST(DATEADD(DAY, 3, GETDATE()) AS date),
        2, 'Pending', 'Customer');
SET @r = SCOPE_IDENTITY();

INSERT INTO PAYMENT (ReservationID, Amount, PaymentMethod, PaymentStatus, PaymentType)
VALUES (@r, 1500.00, 'Credit/Debit Card', 'Paid', 'Down Payment');

-- To remove the test data later:
-- DELETE FROM PAYMENT     WHERE ReservationID IN (SELECT ReservationID FROM RESERVATION WHERE CustomerID IN (SELECT CustomerID FROM CUSTOMER WHERE FirstName='Test' AND LastName='Customer'));
-- DELETE FROM RESERVATION WHERE CustomerID IN (SELECT CustomerID FROM CUSTOMER WHERE FirstName='Test' AND LastName='Customer');
-- DELETE FROM CUSTOMER    WHERE FirstName='Test' AND LastName='Customer';
--------------------------------------------------------------------------- */
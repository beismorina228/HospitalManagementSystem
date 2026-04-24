IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = 'Admin')
    INSERT INTO dbo.Roles (Name) VALUES ('Admin');
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = 'Doctor')
    INSERT INTO dbo.Roles (Name) VALUES ('Doctor');
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = 'Receptionist')
    INSERT INTO dbo.Roles (Name) VALUES ('Receptionist');
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Doctors WHERE FullName = 'Dr. Amelia Carter')
BEGIN
    INSERT INTO dbo.Doctors (FullName, Specialization, Availability, Status, ConsultationFee)
    VALUES
        ('Dr. Amelia Carter', 'Cardiology', 'Mon-Fri 09:00-15:00', 'Available', 160.00),
        ('Dr. Noah Bennett', 'Internal Medicine', 'Mon-Sat 10:00-18:00', 'Available', 120.00),
        ('Dr. Sophia Turner', 'Pediatrics', 'Tue-Sun 08:00-14:00', 'Busy', 140.00);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Rooms WHERE RoomNumber = 'ICU-101')
BEGIN
    INSERT INTO dbo.Rooms (RoomNumber, RoomType, DailyRate, Status)
    VALUES
        ('ICU-101', 'ICU', 450.00, 'Operational'),
        ('P-201', 'Private', 250.00, 'Operational'),
        ('N-301', 'Normal', 120.00, 'Operational');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Beds)
BEGIN
    INSERT INTO dbo.Beds (RoomId, BedNumber, Status)
    SELECT RoomId, 'A', 'Free' FROM dbo.Rooms WHERE RoomNumber = 'ICU-101'
    UNION ALL
    SELECT RoomId, 'B', 'Reserved' FROM dbo.Rooms WHERE RoomNumber = 'ICU-101'
    UNION ALL
    SELECT RoomId, 'A', 'Free' FROM dbo.Rooms WHERE RoomNumber = 'P-201'
    UNION ALL
    SELECT RoomId, 'A', 'Occupied' FROM dbo.Rooms WHERE RoomNumber = 'N-301'
    UNION ALL
    SELECT RoomId, 'B', 'Free' FROM dbo.Rooms WHERE RoomNumber = 'N-301';
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Patients WHERE PersonalId = 'PL12345678901')
BEGIN
    INSERT INTO dbo.Patients (FullName, PersonalId, DateOfBirth, Gender, Phone, Address, BloodGroup, Allergies)
    VALUES
        ('Olivia Morgan', 'PL12345678901', '1991-04-03', 'Female', '+48 501 111 222', '12 River Street, Warsaw', 'A+', 'Penicillin'),
        ('Liam Edwards', 'PL22345678902', '1985-10-21', 'Male', '+48 501 333 444', '45 Oak Avenue, Krakow', 'O-', 'None'),
        ('Emma Collins', 'PL32345678903', '2000-01-15', 'Female', '+48 501 555 666', '19 Pine Road, Gdansk', 'B+', 'Peanuts');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = 'admin')
BEGIN
    INSERT INTO dbo.Users (RoleId, DoctorId, Username, PasswordHash, DisplayName, IsActive)
    VALUES
        ((SELECT RoleId FROM dbo.Roles WHERE Name = 'Admin'), NULL, 'admin', '240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9', 'System Administrator', 1),
        ((SELECT RoleId FROM dbo.Roles WHERE Name = 'Doctor'), (SELECT TOP 1 DoctorId FROM dbo.Doctors WHERE FullName = 'Dr. Amelia Carter'), 'doctor', 'f348d5628621f3d8f59c8cabda0f8eb0aa7e0514a90be7571020b1336f26c113', 'Dr. Amelia Carter', 1),
        ((SELECT RoleId FROM dbo.Roles WHERE Name = 'Receptionist'), NULL, 'reception', '5145dba3b6bda2d610d2c5c435a1c2481eefd3146b6a7e004ad73f794386e031', 'Front Desk Reception', 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Appointments)
BEGIN
    INSERT INTO dbo.Appointments (PatientId, DoctorId, AppointmentDateTime, Status, ConsultationFee, Notes)
    VALUES
        ((SELECT PatientId FROM dbo.Patients WHERE PersonalId = 'PL12345678901'),
         (SELECT DoctorId FROM dbo.Doctors WHERE FullName = 'Dr. Amelia Carter'),
         DATEADD(hour, 2, CAST(CAST(GETDATE() AS date) AS datetime)),
         'Upcoming',
         160.00,
         'Cardiology follow-up'),
        ((SELECT PatientId FROM dbo.Patients WHERE PersonalId = 'PL22345678902'),
         (SELECT DoctorId FROM dbo.Doctors WHERE FullName = 'Dr. Noah Bennett'),
         DATEADD(hour, 5, CAST(CAST(GETDATE() AS date) AS datetime)),
         'Busy',
         120.00,
         'General consultation'),
        ((SELECT PatientId FROM dbo.Patients WHERE PersonalId = 'PL32345678903'),
         (SELECT DoctorId FROM dbo.Doctors WHERE FullName = 'Dr. Sophia Turner'),
         DATEADD(day, -1, DATEADD(hour, 11, CAST(CAST(GETDATE() AS date) AS datetime))),
         'Completed',
         140.00,
         'Pediatric review');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.MedicalRecords)
BEGIN
    INSERT INTO dbo.MedicalRecords (PatientId, DoctorId, AppointmentId, Diagnosis, Prescription, Notes, RecordDate)
    VALUES
        ((SELECT PatientId FROM dbo.Patients WHERE PersonalId = 'PL32345678903'),
         (SELECT DoctorId FROM dbo.Doctors WHERE FullName = 'Dr. Sophia Turner'),
         (SELECT TOP 1 AppointmentId FROM dbo.Appointments WHERE Status = 'Completed'),
         'Seasonal viral infection',
         'Paracetamol 500mg twice daily for 3 days',
         'Hydration and rest recommended.',
         DATEADD(day, -1, CAST(GETDATE() AS date)));
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Admissions)
BEGIN
    INSERT INTO dbo.Admissions (PatientId, DoctorId, BedId, AdmissionDate, DischargeDate, Status, Reason)
    VALUES
        ((SELECT PatientId FROM dbo.Patients WHERE PersonalId = 'PL22345678902'),
         (SELECT DoctorId FROM dbo.Doctors WHERE FullName = 'Dr. Noah Bennett'),
         (SELECT TOP 1 BedId FROM dbo.Beds b INNER JOIN dbo.Rooms r ON r.RoomId = b.RoomId WHERE r.RoomNumber = 'N-301' AND b.BedNumber = 'A'),
         DATEADD(day, -2, GETDATE()),
         NULL,
         'Active',
         'Observation after dehydration treatment');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Invoices)
BEGIN
    INSERT INTO dbo.Invoices (PatientId, AppointmentId, AdmissionId, InvoiceDate, TotalAmount, PaymentStatus, PaidDate, Notes)
    VALUES
        ((SELECT PatientId FROM dbo.Patients WHERE PersonalId = 'PL32345678903'),
         (SELECT TOP 1 AppointmentId FROM dbo.Appointments WHERE Status = 'Completed'),
         NULL,
         DATEADD(day, -1, GETDATE()),
         140.00,
         'Paid',
         DATEADD(day, -1, GETDATE()),
         'Consultation settled at cashier');

    INSERT INTO dbo.InvoiceItems (InvoiceId, ItemType, Description, Quantity, UnitPrice, LineTotal)
    SELECT TOP 1 InvoiceId, 'Consultation', 'Completed pediatric consultation', 1, 140.00, 140.00
    FROM dbo.Invoices
    ORDER BY InvoiceId DESC;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Medicines)
BEGIN
    INSERT INTO dbo.Medicines (Name, StockQuantity, UnitPrice, Description)
    VALUES
        ('Paracetamol 500mg', 120, 9.50, 'Pain relief and fever reduction'),
        ('Amoxicillin 250mg', 45, 18.00, 'Antibiotic used for bacterial infections'),
        ('Saline 500ml', 32, 14.75, 'IV hydration support');
END
GO

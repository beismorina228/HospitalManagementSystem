IF OBJECT_ID('dbo.Roles', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Roles
    (
        RoleId INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(50) NOT NULL UNIQUE
    );
END
GO

IF OBJECT_ID('dbo.Doctors', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Doctors
    (
        DoctorId INT IDENTITY(1,1) PRIMARY KEY,
        FullName NVARCHAR(120) NOT NULL,
        Specialization NVARCHAR(120) NOT NULL,
        Availability NVARCHAR(200) NOT NULL,
        Status NVARCHAR(20) NOT NULL,
        ConsultationFee DECIMAL(10,2) NOT NULL CONSTRAINT DF_Doctors_ConsultationFee DEFAULT 0,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Doctors_CreatedAt DEFAULT SYSUTCDATETIME()
    );
END
GO

IF OBJECT_ID('dbo.Patients', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Patients
    (
        PatientId INT IDENTITY(1,1) PRIMARY KEY,
        FullName NVARCHAR(120) NOT NULL,
        PersonalId NVARCHAR(30) NOT NULL UNIQUE,
        DateOfBirth DATE NOT NULL,
        Gender NVARCHAR(20) NOT NULL,
        Phone NVARCHAR(30) NOT NULL,
        Address NVARCHAR(200) NOT NULL,
        BloodGroup NVARCHAR(10) NOT NULL,
        Allergies NVARCHAR(250) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Patients_CreatedAt DEFAULT SYSUTCDATETIME()
    );
END
GO

IF OBJECT_ID('dbo.Rooms', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Rooms
    (
        RoomId INT IDENTITY(1,1) PRIMARY KEY,
        RoomNumber NVARCHAR(20) NOT NULL UNIQUE,
        RoomType NVARCHAR(20) NOT NULL,
        DailyRate DECIMAL(10,2) NOT NULL,
        Status NVARCHAR(20) NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Rooms_CreatedAt DEFAULT SYSUTCDATETIME()
    );
END
GO

IF OBJECT_ID('dbo.Beds', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Beds
    (
        BedId INT IDENTITY(1,1) PRIMARY KEY,
        RoomId INT NOT NULL,
        BedNumber NVARCHAR(20) NOT NULL,
        Status NVARCHAR(20) NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Beds_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_Beds_Rooms FOREIGN KEY (RoomId) REFERENCES dbo.Rooms(RoomId),
        CONSTRAINT UQ_Beds_RoomBed UNIQUE (RoomId, BedNumber)
    );
END
GO

IF OBJECT_ID('dbo.Users', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        UserId INT IDENTITY(1,1) PRIMARY KEY,
        RoleId INT NOT NULL,
        DoctorId INT NULL,
        Username NVARCHAR(50) NOT NULL UNIQUE,
        PasswordHash NVARCHAR(256) NOT NULL,
        DisplayName NVARCHAR(120) NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleId),
        CONSTRAINT FK_Users_Doctors FOREIGN KEY (DoctorId) REFERENCES dbo.Doctors(DoctorId)
    );
END
GO

IF OBJECT_ID('dbo.Appointments', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Appointments
    (
        AppointmentId INT IDENTITY(1,1) PRIMARY KEY,
        PatientId INT NOT NULL,
        DoctorId INT NOT NULL,
        AppointmentDateTime DATETIME2 NOT NULL,
        Status NVARCHAR(20) NOT NULL,
        ConsultationFee DECIMAL(10,2) NOT NULL,
        Notes NVARCHAR(250) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Appointments_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_Appointments_Patients FOREIGN KEY (PatientId) REFERENCES dbo.Patients(PatientId),
        CONSTRAINT FK_Appointments_Doctors FOREIGN KEY (DoctorId) REFERENCES dbo.Doctors(DoctorId)
    );

    CREATE UNIQUE INDEX IX_Appointments_DoctorDate
        ON dbo.Appointments(DoctorId, AppointmentDateTime);
END
GO

IF OBJECT_ID('dbo.MedicalRecords', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MedicalRecords
    (
        MedicalRecordId INT IDENTITY(1,1) PRIMARY KEY,
        PatientId INT NOT NULL,
        DoctorId INT NOT NULL,
        AppointmentId INT NULL,
        Diagnosis NVARCHAR(300) NOT NULL,
        Prescription NVARCHAR(MAX) NOT NULL,
        Notes NVARCHAR(MAX) NULL,
        RecordDate DATE NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_MedicalRecords_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_MedicalRecords_Patients FOREIGN KEY (PatientId) REFERENCES dbo.Patients(PatientId),
        CONSTRAINT FK_MedicalRecords_Doctors FOREIGN KEY (DoctorId) REFERENCES dbo.Doctors(DoctorId),
        CONSTRAINT FK_MedicalRecords_Appointments FOREIGN KEY (AppointmentId) REFERENCES dbo.Appointments(AppointmentId)
    );

    CREATE UNIQUE INDEX IX_MedicalRecords_Appointment
        ON dbo.MedicalRecords(AppointmentId)
        WHERE AppointmentId IS NOT NULL;
END
GO

IF OBJECT_ID('dbo.Admissions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Admissions
    (
        AdmissionId INT IDENTITY(1,1) PRIMARY KEY,
        PatientId INT NOT NULL,
        DoctorId INT NULL,
        BedId INT NOT NULL,
        AdmissionDate DATETIME2 NOT NULL,
        DischargeDate DATETIME2 NULL,
        Status NVARCHAR(20) NOT NULL,
        Reason NVARCHAR(250) NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Admissions_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_Admissions_Patients FOREIGN KEY (PatientId) REFERENCES dbo.Patients(PatientId),
        CONSTRAINT FK_Admissions_Doctors FOREIGN KEY (DoctorId) REFERENCES dbo.Doctors(DoctorId),
        CONSTRAINT FK_Admissions_Beds FOREIGN KEY (BedId) REFERENCES dbo.Beds(BedId)
    );
END
GO

IF OBJECT_ID('dbo.Invoices', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Invoices
    (
        InvoiceId INT IDENTITY(1,1) PRIMARY KEY,
        PatientId INT NOT NULL,
        AppointmentId INT NULL,
        AdmissionId INT NULL,
        InvoiceDate DATETIME2 NOT NULL,
        TotalAmount DECIMAL(12,2) NOT NULL,
        PaymentStatus NVARCHAR(20) NOT NULL,
        PaidDate DATETIME2 NULL,
        Notes NVARCHAR(250) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Invoices_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_Invoices_Patients FOREIGN KEY (PatientId) REFERENCES dbo.Patients(PatientId),
        CONSTRAINT FK_Invoices_Appointments FOREIGN KEY (AppointmentId) REFERENCES dbo.Appointments(AppointmentId),
        CONSTRAINT FK_Invoices_Admissions FOREIGN KEY (AdmissionId) REFERENCES dbo.Admissions(AdmissionId)
    );
END
GO

IF OBJECT_ID('dbo.InvoiceItems', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.InvoiceItems
    (
        InvoiceItemId INT IDENTITY(1,1) PRIMARY KEY,
        InvoiceId INT NOT NULL,
        ItemType NVARCHAR(50) NOT NULL,
        Description NVARCHAR(200) NOT NULL,
        Quantity INT NOT NULL,
        UnitPrice DECIMAL(10,2) NOT NULL,
        LineTotal DECIMAL(12,2) NOT NULL,
        CONSTRAINT FK_InvoiceItems_Invoices FOREIGN KEY (InvoiceId) REFERENCES dbo.Invoices(InvoiceId)
    );
END
GO

IF OBJECT_ID('dbo.Medicines', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Medicines
    (
        MedicineId INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(120) NOT NULL UNIQUE,
        StockQuantity INT NOT NULL,
        UnitPrice DECIMAL(10,2) NOT NULL,
        Description NVARCHAR(250) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Medicines_CreatedAt DEFAULT SYSUTCDATETIME()
    );
END
GO

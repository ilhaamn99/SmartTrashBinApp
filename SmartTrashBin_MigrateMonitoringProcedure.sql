USE [SmartTrashBinDB]
GO

ALTER PROCEDURE [dbo].[sp_InsertMonitoring]
	@CompanyCode VARCHAR(20),
	@BinID       INT,
	@Waktu       DATETIME,
	@JarakSensor VARCHAR(20),
	@Kapasitas   VARCHAR(20),
	@Status      VARCHAR(30),
	@Alarm       VARCHAR(20),
	@CreatedBy   VARCHAR(100)
AS
BEGIN
	SET NOCOUNT ON;

	INSERT INTO dbo.MonitoringHistory
		(CompanyCode, Waktu, JarakSensor, Kapasitas, Status, Alarm,
		 IsDeleted, CreatedBy, CreatedDate, LastUpdatedBy, LastUpdatedDate, BinID)
	VALUES
		(@CompanyCode, @Waktu, @JarakSensor, @Kapasitas, @Status, @Alarm,
		 0, @CreatedBy, GETDATE(), @CreatedBy, GETDATE(), @BinID);
END
GO

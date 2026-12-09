CREATE PROCEDURE roamly.RecordCapturedShare
    @ShareId uniqueidentifier,
    @PayerId uniqueidentifier,
    @ProviderCode varchar(32),
    @ProviderReference nvarchar(160),
    @CurrencyCode char(3),
    @AmountMinor bigint
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF NULLIF(TRIM(@ProviderCode), '') IS NULL OR NULLIF(TRIM(@ProviderReference), '') IS NULL
        THROW 50100, 'A verified capture reference is required.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @BookingId uniqueidentifier, @Currency char(3), @Gross bigint,
                @Mode varchar(5), @Status varchar(16), @ExpiresUtc datetime2(3),
                @TravelerId uniqueidentifier, @PaidUtc datetime2(3),
                @PreviousProvider varchar(32), @PreviousReference nvarchar(160),
                @Count int, @Allocated decimal(38,0);

        SELECT @BookingId = BookingId FROM roamly.PaymentShares WHERE ShareId = @ShareId;
        IF @BookingId IS NULL THROW 50101, 'Unknown payment share.', 1;

        SELECT @Currency = CurrencyCode, @Gross = GrossMinor, @Mode = PaymentMode,
               @Status = Status, @ExpiresUtc = PaymentExpiresUtc, @TravelerId = TravelerId
        FROM roamly.Bookings WITH (UPDLOCK, HOLDLOCK) WHERE BookingId = @BookingId;

        IF @CurrencyCode IS NULL OR @CurrencyCode <> @Currency OR NOT EXISTS (
            SELECT 1 FROM roamly.PaymentShares
            WHERE ShareId = @ShareId AND BookingId = @BookingId AND PayerId = @PayerId AND AmountMinor = @AmountMinor
        ) THROW 50102, 'Payer, amount or currency does not match.', 1;

        SELECT @PaidUtc = PaidUtc, @PreviousProvider = ProviderCode, @PreviousReference = ProviderReference
        FROM roamly.PaymentShares WHERE ShareId = @ShareId;

        IF @PaidUtc IS NOT NULL
        BEGIN
            IF @PreviousProvider <> @ProviderCode OR @PreviousReference <> @ProviderReference
                THROW 50103, 'This share already has a capture.', 1;
            COMMIT;
            RETURN;
        END;

        IF @Status <> 'PendingPayment' OR @ExpiresUtc <= SYSUTCDATETIME()
            THROW 50104, 'This booking payment is closed.', 1;

        SELECT @Count = COUNT(*), @Allocated = SUM(CONVERT(decimal(38,0), AmountMinor))
        FROM roamly.PaymentShares WITH (UPDLOCK, HOLDLOCK) WHERE BookingId = @BookingId;

        IF @Allocated <> @Gross OR (@Mode = 'Full' AND @Count <> 1) OR (@Mode = 'Split' AND @Count < 2)
           OR NOT EXISTS (SELECT 1 FROM roamly.PaymentShares WHERE BookingId = @BookingId AND PayerId = @TravelerId)
            THROW 50105, 'Shares do not match booking total or payment mode.', 1;

        DECLARE @Now datetime2(3) = SYSUTCDATETIME();
        UPDATE roamly.PaymentShares
        SET PaidUtc = @Now, ProviderCode = @ProviderCode, ProviderReference = @ProviderReference
        WHERE ShareId = @ShareId;

        IF NOT EXISTS (SELECT 1 FROM roamly.PaymentShares WHERE BookingId = @BookingId AND PaidUtc IS NULL)
            UPDATE roamly.Bookings SET Status = 'Confirmed', ConfirmedUtc = @Now WHERE BookingId = @BookingId;

        COMMIT;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK;
        THROW;
    END CATCH;
END;

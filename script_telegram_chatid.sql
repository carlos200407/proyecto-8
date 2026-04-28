IF COL_LENGTH('Personal', 'TelegramChatId') IS NULL
BEGIN
    ALTER TABLE Personal
    ADD TelegramChatId VARCHAR(30) NULL;
END;


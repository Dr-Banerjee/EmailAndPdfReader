CREATE TABLE emails."emailReading" (
    "id" uuid PRIMARY KEY,
    "emailMessageId" uuid NOT NULL REFERENCES emails."emailMessage" ("id"),
    "summary" text NOT NULL,
    "modelName" text NOT NULL,
    "readAt" timestamptz NOT NULL,
    CONSTRAINT "emailReadingEmailMessageIdKey" UNIQUE ("emailMessageId")
);

CREATE TABLE emails."outbox" (
    "id" uuid PRIMARY KEY,
    "emailMessageId" uuid NOT NULL REFERENCES emails."emailMessage" ("id"),
    "createdAt" timestamptz NOT NULL,
    "publishedAt" timestamptz NULL
);

CREATE INDEX "outboxUnpublishedCreatedAtIdx"
    ON emails."outbox" ("createdAt")
    WHERE "publishedAt" IS NULL;

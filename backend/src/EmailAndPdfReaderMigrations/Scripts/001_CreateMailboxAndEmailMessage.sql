CREATE SCHEMA IF NOT EXISTS emails;

CREATE TABLE emails."mailbox" (
    "id" uuid PRIMARY KEY,
    "address" text NOT NULL,
    "lastReadAt" timestamptz NULL,
    CONSTRAINT "mailboxAddressKey" UNIQUE ("address")
);

CREATE TABLE emails."emailMessage" (
    "id" uuid PRIMARY KEY,
    "mailboxId" uuid NOT NULL REFERENCES emails."mailbox" ("id"),
    "externalId" text NOT NULL,
    "subject" text NOT NULL,
    "fromAddress" text NOT NULL,
    "fromName" text NULL,
    "receivedAt" timestamptz NOT NULL,
    "bodyText" text NOT NULL,
    CONSTRAINT "emailMessageMailboxExternalIdKey" UNIQUE ("mailboxId", "externalId")
);

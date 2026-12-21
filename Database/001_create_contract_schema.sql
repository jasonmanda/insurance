-- Insurance contract domain schema for the AI assistant.
-- Apply once before enabling Database:SeedFakeData.
CREATE TABLE IF NOT EXISTS insurance_products (
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
 code varchar(40) NOT NULL UNIQUE,
 name varchar(160) NOT NULL,
 category varchar(40) NOT NULL CHECK (category IN ('AUTO','HEALTH','LIFE','TRAVEL','PROPERTY','OTHER')),
 description text,
 is_active boolean NOT NULL DEFAULT true,
 created_at timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE IF NOT EXISTS insurance_contracts (
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
 contract_number varchar(60) NOT NULL UNIQUE,
 policyholder_id uuid NOT NULL,
 product_id uuid NOT NULL REFERENCES insurance_products(id),
 status varchar(20) NOT NULL CHECK (status IN ('DRAFT','PENDING','ACTIVE','SUSPENDED','EXPIRED','CANCELLED')),
 start_date date NOT NULL,
 end_date date NOT NULL,
 renewal_date date,
 renewal_amount numeric(14,2) NOT NULL CHECK (renewal_amount >= 0),
 currency_code char(3) NOT NULL DEFAULT 'XOF' CHECK (currency_code ~ '^[A-Z]{3}$'),
 created_at timestamptz NOT NULL DEFAULT now(),
 updated_at timestamptz NOT NULL DEFAULT now(),
 CHECK (end_date >= start_date)
);
CREATE INDEX IF NOT EXISTS ix_insurance_contracts_policyholder_status
 ON insurance_contracts(policyholder_id,status);
CREATE INDEX IF NOT EXISTS ix_insurance_contracts_renewal_date
 ON insurance_contracts(renewal_date) WHERE status='ACTIVE';

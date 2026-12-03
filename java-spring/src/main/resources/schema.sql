CREATE TABLE investment (
    id          BIGINT       NOT NULL PRIMARY KEY,
    user_id     BIGINT       NOT NULL,
    name        VARCHAR(200) NOT NULL,
    symbol      VARCHAR(20)  NOT NULL,
    asset_type  VARCHAR(20)  NOT NULL
);

CREATE INDEX ix_investment_user ON investment (user_id);

CREATE TABLE purchase (
    id               BIGINT        NOT NULL AUTO_INCREMENT PRIMARY KEY,
    investment_id    BIGINT        NOT NULL,
    shares           DECIMAL(19,6) NOT NULL CHECK (shares > 0),
    price_per_share  DECIMAL(19,4) NOT NULL CHECK (price_per_share >= 0),
    purchase_date    DATE          NOT NULL,
    CONSTRAINT fk_purchase_investment FOREIGN KEY (investment_id) REFERENCES investment (id)
);

CREATE INDEX ix_purchase_investment ON purchase (investment_id);

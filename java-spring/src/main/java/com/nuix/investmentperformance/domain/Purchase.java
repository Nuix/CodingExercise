package com.nuix.investmentperformance.domain;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.FetchType;
import jakarta.persistence.GeneratedValue;
import jakarta.persistence.GenerationType;
import jakarta.persistence.Id;
import jakarta.persistence.JoinColumn;
import jakarta.persistence.ManyToOne;
import jakarta.persistence.Table;

import java.math.BigDecimal;
import java.time.LocalDate;

/**
 * One buy transaction (a "lot") that makes up part of an {@link Investment}.
 * Shares are fractional-capable because mutual funds are commonly bought in fractions.
 */
@Entity
@Table(name = "purchase")
public class Purchase {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "investment_id", nullable = false)
    private Investment investment;

    @Column(nullable = false, precision = 19, scale = 6)
    private BigDecimal shares;

    @Column(name = "price_per_share", nullable = false, precision = 19, scale = 4)
    private BigDecimal pricePerShare;

    @Column(name = "purchase_date", nullable = false)
    private LocalDate purchaseDate;

    protected Purchase() {
        // required by JPA
    }

    public Purchase(BigDecimal shares, BigDecimal pricePerShare, LocalDate purchaseDate) {
        this.shares = shares;
        this.pricePerShare = pricePerShare;
        this.purchaseDate = purchaseDate;
    }

    public BigDecimal getShares() {
        return shares;
    }

    public BigDecimal getPricePerShare() {
        return pricePerShare;
    }

    public LocalDate getPurchaseDate() {
        return purchaseDate;
    }
}

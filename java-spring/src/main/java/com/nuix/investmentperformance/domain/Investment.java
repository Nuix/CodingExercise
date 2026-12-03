package com.nuix.investmentperformance.domain;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.EnumType;
import jakarta.persistence.Enumerated;
import jakarta.persistence.Id;
import jakarta.persistence.OneToMany;
import jakarta.persistence.Table;

import java.util.ArrayList;
import java.util.Collections;
import java.util.List;

/**
 * A user's holding in one security. It is made up of one or more {@link Purchase} lots.
 * An investment with no remaining lots has been fully sold and is not a "current" investment.
 */
@Entity
@Table(name = "investment")
public class Investment {

    @Id
    private Long id;

    @Column(name = "user_id", nullable = false)
    private Long userId;

    @Column(nullable = false)
    private String name;

    @Column(nullable = false)
    private String symbol;

    @Enumerated(EnumType.STRING)
    @Column(name = "asset_type", nullable = false)
    private AssetType assetType;

    @OneToMany(mappedBy = "investment")
    private List<Purchase> purchases = new ArrayList<>();

    protected Investment() {
        // required by JPA
    }

    public Long getId() {
        return id;
    }

    public Long getUserId() {
        return userId;
    }

    public String getName() {
        return name;
    }

    public String getSymbol() {
        return symbol;
    }

    public AssetType getAssetType() {
        return assetType;
    }

    public List<Purchase> getPurchases() {
        return Collections.unmodifiableList(purchases);
    }
}

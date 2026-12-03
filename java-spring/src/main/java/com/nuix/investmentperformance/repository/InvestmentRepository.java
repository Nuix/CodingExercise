package com.nuix.investmentperformance.repository;

import com.nuix.investmentperformance.domain.Investment;
import org.springframework.data.jpa.repository.EntityGraph;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.util.List;
import java.util.Optional;

public interface InvestmentRepository extends JpaRepository<Investment, Long> {

    /**
     * The user's current investments: those that still have at least one purchase lot.
     * Fully sold investments have no lots left and are excluded.
     */
    @Query("""
            select i from Investment i
            where i.userId = :userId
              and exists (select 1 from Purchase p where p.investment = i)
            order by i.id
            """)
    List<Investment> findCurrentByUserId(@Param("userId") long userId);

    /** One of the user's investments with its purchases loaded. Scoping by user prevents cross-user access. */
    @EntityGraph(attributePaths = "purchases")
    Optional<Investment> findByIdAndUserId(long id, long userId);
}

package com.nuix.investmentperformance.service;

import com.nuix.investmentperformance.dto.InvestmentDetails;
import com.nuix.investmentperformance.dto.InvestmentSummary;
import com.nuix.investmentperformance.domain.Investment;
import com.nuix.investmentperformance.domain.InvestmentPerformanceCalculator;
import com.nuix.investmentperformance.domain.PerformanceResult;
import com.nuix.investmentperformance.pricing.PriceProvider;
import com.nuix.investmentperformance.repository.InvestmentRepository;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.math.BigDecimal;
import java.time.Clock;
import java.time.LocalDate;
import java.util.List;

@Service
public class InvestmentService {

    private static final Logger log = LoggerFactory.getLogger(InvestmentService.class);

    private final InvestmentRepository repository;
    private final PriceProvider priceProvider;
    private final InvestmentPerformanceCalculator calculator;
    private final Clock clock;

    public InvestmentService(InvestmentRepository repository,
                             PriceProvider priceProvider,
                             InvestmentPerformanceCalculator calculator,
                             Clock clock) {
        this.repository = repository;
        this.priceProvider = priceProvider;
        this.calculator = calculator;
        this.clock = clock;
    }

    /** The user's current investments (id and name). A user with none gets an empty list. */
    @Transactional(readOnly = true)
    public List<InvestmentSummary> listCurrentInvestments(long userId) {
        List<InvestmentSummary> investments = repository.findCurrentByUserId(userId).stream()
                .map(i -> new InvestmentSummary(i.getId(), i.getName()))
                .toList();
        log.info("Found {} current investment(s) for user {}", investments.size(), userId);
        return investments;
    }

    /**
     * Performance details of one of the user's investments.
     *
     * @throws InvestmentNotFoundException if it does not exist, belongs to another user, or has no shares left
     * @throws com.nuix.investmentperformance.pricing.PriceUnavailableException if no current price can be obtained
     */
    @Transactional(readOnly = true)
    public InvestmentDetails getInvestmentDetails(long userId, long investmentId) {
        Investment investment = repository.findByIdAndUserId(investmentId, userId)
                .filter(i -> !i.getPurchases().isEmpty())
                .orElseThrow(() -> {
                    log.warn("Investment {} not found for user {}", investmentId, userId);
                    return new InvestmentNotFoundException(userId, investmentId);
                });

        BigDecimal currentPrice = priceProvider.getCurrentPrice(investment.getSymbol());
        PerformanceResult result = calculator.calculate(
                investment.getPurchases(), currentPrice, LocalDate.now(clock));

        log.info("Calculated performance for investment {} of user {}: term={}, gainLoss={}",
                investmentId, userId, result.term(), result.totalGainLoss());
        return new InvestmentDetails(
                investment.getId(),
                investment.getName(),
                result.shares(),
                result.costBasisPerShare(),
                result.currentPrice(),
                result.currentValue(),
                result.term().label(),
                result.totalGainLoss());
    }
}

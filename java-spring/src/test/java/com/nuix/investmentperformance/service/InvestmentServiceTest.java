package com.nuix.investmentperformance.service;

import com.nuix.investmentperformance.domain.Investment;
import com.nuix.investmentperformance.domain.InvestmentPerformanceCalculator;
import com.nuix.investmentperformance.domain.Purchase;
import com.nuix.investmentperformance.dto.InvestmentDetails;
import com.nuix.investmentperformance.dto.InvestmentSummary;
import com.nuix.investmentperformance.pricing.PriceProvider;
import com.nuix.investmentperformance.pricing.PriceUnavailableException;
import com.nuix.investmentperformance.repository.InvestmentRepository;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.extension.ExtendWith;
import org.mockito.Mock;
import org.mockito.junit.jupiter.MockitoExtension;
import org.springframework.test.util.ReflectionTestUtils;

import java.math.BigDecimal;
import java.time.Clock;
import java.time.Instant;
import java.time.LocalDate;
import java.time.ZoneOffset;
import java.util.List;
import java.util.Optional;

import static org.assertj.core.api.Assertions.assertThat;
import static org.assertj.core.api.Assertions.assertThatThrownBy;
import static org.mockito.ArgumentMatchers.anyString;
import static org.mockito.Mockito.never;
import static org.mockito.Mockito.verify;
import static org.mockito.Mockito.when;

@ExtendWith(MockitoExtension.class)
class InvestmentServiceTest {

    private static final Clock CLOCK = Clock.fixed(Instant.parse("2026-12-03T12:00:00Z"), ZoneOffset.UTC);

    @Mock
    private InvestmentRepository repository;

    @Mock
    private PriceProvider priceProvider;

    private InvestmentService service;

    @BeforeEach
    void setUp() {
        service = new InvestmentService(repository, priceProvider, new InvestmentPerformanceCalculator(), CLOCK);
    }

    private static Investment investment(long id, long userId, String name, String symbol, Purchase... purchases) {
        Investment investment = new TestInvestment();
        ReflectionTestUtils.setField(investment, "id", id);
        ReflectionTestUtils.setField(investment, "userId", userId);
        ReflectionTestUtils.setField(investment, "name", name);
        ReflectionTestUtils.setField(investment, "symbol", symbol);
        ReflectionTestUtils.setField(investment, "purchases", List.of(purchases));
        return investment;
    }

    private static Purchase purchase(String shares, String price, LocalDate date) {
        return new Purchase(new BigDecimal(shares), new BigDecimal(price), date);
    }

    /** Investment has a protected constructor (JPA); this makes it constructible in a unit test. */
    private static class TestInvestment extends Investment {
    }

    @Test
    void listReturnsIdAndNameOfCurrentInvestments() {
        when(repository.findCurrentByUserId(1L)).thenReturn(List.of(
                investment(1, 1, "ACME Corp", "ACME"),
                investment(2, 1, "Contoso Bond", "CNTB")));

        List<InvestmentSummary> result = service.listCurrentInvestments(1L);

        assertThat(result).containsExactly(
                new InvestmentSummary(1, "ACME Corp"),
                new InvestmentSummary(2, "Contoso Bond"));
    }

    @Test
    void listIsEmptyWhenUserHasNoInvestments() {
        when(repository.findCurrentByUserId(99L)).thenReturn(List.of());

        assertThat(service.listCurrentInvestments(99L)).isEmpty();
    }

    @Test
    void detailsAreCalculatedFromPurchasesAndCurrentPrice() {
        Investment acme = investment(1, 1, "ACME Corp", "ACME",
                purchase("10", "100.00", LocalDate.of(2025, 1, 15)),
                purchase("5", "120.00", LocalDate.of(2026, 3, 1)));
        when(repository.findByIdAndUserId(1L, 1L)).thenReturn(Optional.of(acme));
        when(priceProvider.getCurrentPrice("ACME")).thenReturn(new BigDecimal("130.00"));

        InvestmentDetails details = service.getInvestmentDetails(1L, 1L);

        assertThat(details.id()).isEqualTo(1L);
        assertThat(details.name()).isEqualTo("ACME Corp");
        assertThat(details.shares()).isEqualByComparingTo("15");
        assertThat(details.costBasisPerShare()).isEqualByComparingTo("106.6667");
        assertThat(details.currentPrice()).isEqualByComparingTo("130.0000");
        assertThat(details.currentValue()).isEqualByComparingTo("1950.00");
        assertThat(details.term()).isEqualTo("Long");
        assertThat(details.totalGainLoss()).isEqualByComparingTo("350.00");
    }

    @Test
    void termUsesTheInjectedClockNotTheSystemClock() {
        Investment recent = investment(2, 1, "Contoso Bond", "CNTB",
                purchase("20", "98.50", LocalDate.of(2026, 6, 10)));
        when(repository.findByIdAndUserId(2L, 1L)).thenReturn(Optional.of(recent));
        when(priceProvider.getCurrentPrice("CNTB")).thenReturn(new BigDecimal("101.25"));

        assertThat(service.getInvestmentDetails(1L, 2L).term()).isEqualTo("Short");
    }

    @Test
    void unknownOrOtherUsersInvestmentIsNotFound() {
        when(repository.findByIdAndUserId(5L, 1L)).thenReturn(Optional.empty());

        assertThatThrownBy(() -> service.getInvestmentDetails(1L, 5L))
                .isInstanceOf(InvestmentNotFoundException.class);
        verify(priceProvider, never()).getCurrentPrice(anyString());
    }

    @Test
    void fullySoldInvestmentWithNoPurchasesIsNotFound() {
        when(repository.findByIdAndUserId(4L, 1L))
                .thenReturn(Optional.of(investment(4, 1, "Legacy Holdings Inc", "LGCY")));

        assertThatThrownBy(() -> service.getInvestmentDetails(1L, 4L))
                .isInstanceOf(InvestmentNotFoundException.class);
        verify(priceProvider, never()).getCurrentPrice(anyString());
    }

    @Test
    void priceFailureIsPropagatedSoTheApiCanReportServiceUnavailable() {
        Investment delisted = investment(6, 2, "Delisted Corp", "DLST",
                purchase("5", "10.00", LocalDate.of(2025, 5, 5)));
        when(repository.findByIdAndUserId(6L, 2L)).thenReturn(Optional.of(delisted));
        when(priceProvider.getCurrentPrice("DLST")).thenThrow(new PriceUnavailableException("DLST"));

        assertThatThrownBy(() -> service.getInvestmentDetails(2L, 6L))
                .isInstanceOf(PriceUnavailableException.class);
    }
}

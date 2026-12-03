package com.nuix.investmentperformance.config;

import com.nuix.investmentperformance.domain.InvestmentPerformanceCalculator;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;

import java.time.Clock;

@Configuration
public class AppConfig {

    /** The clock is injected (not read statically) so "today" can be fixed in tests. */
    @Bean
    public Clock clock() {
        return Clock.systemDefaultZone();
    }

    @Bean
    public InvestmentPerformanceCalculator investmentPerformanceCalculator() {
        return new InvestmentPerformanceCalculator();
    }
}

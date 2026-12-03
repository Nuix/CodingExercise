package com.nuix.investmentperformance.dto;

import java.time.Instant;

/** The single error shape returned for every failed request. */
public record ApiError(int status, String title, String detail, String path, Instant timestamp) {
}

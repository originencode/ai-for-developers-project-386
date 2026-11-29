using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Calendar.WebApi.Data;

// SQLite stores DateTime as text and reads it back with Kind=Unspecified;
// by domain convention every stored value is UTC (ADR-0002), so restore the kind on read.
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

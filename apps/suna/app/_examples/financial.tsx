"use client";
import { useState } from "react";
import {
  Amount,
  BalanceDisplay,
  CurrencyInput,
  CurrencySelect,
  PaymentMethod,
  PaymentStatus,
  TransactionId,
  TransactionStatus,
} from "@huzstudio/suna-ui";

export function AmountExample() {
  return (
    <Amount amountMinor="129900" currency="TRY" exponent={2} locale="tr-TR" />
  );
}

export function PaymentStatusExample() {
  return (
    <>
      <PaymentStatus status="Authorized" />
      <PaymentStatus status="Captured" />
      <PaymentStatus status="Refunded" />
    </>
  );
}

export function TransactionStatusExample() {
  return (
    <>
      <TransactionStatus status="Pending" />
      <TransactionStatus status="Succeeded" />
      <TransactionStatus status="Unknown" />
    </>
  );
}

export function CurrencyInputExample() {
  const [minor, setMinor] = useState<string | null>("1250");
  return (
    <div>
      <CurrencyInput aria-label="Amount" currency="TRY" locale="tr-TR"
        defaultValue="12,50" onMinorValueChange={setMinor} />
      <p><output>{minor === null ? "Enter a valid amount" : minor + " kuruş"}</output></p>
    </div>
  );
}

export function CurrencySelectExample() {
  return (
    <CurrencySelect
      aria-label="Invoice currency"
      defaultValue="TRY"
      options={[
        { value: "TRY", label: "Turkish lira (TRY)" },
        { value: "EUR", label: "Euro (EUR)" },
        { value: "USD", label: "US dollar (USD)" },
      ]}
    />
  );
}

export function PaymentMethodExample() {
  return <PaymentMethod brand="Visa" lastFour="4242" />;
}

export function TransactionIdExample() {
  return <TransactionId value="txn_demo_0042" />;
}

export function BalanceDisplayExample() {
  return (
    <BalanceDisplay
      label="Available balance"
      amountMinor="425000"
      currency="USD"
      exponent={2}
      locale="en-US"
    />
  );
}

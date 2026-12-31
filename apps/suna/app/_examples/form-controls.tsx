"use client";
import {
  Button,
  Checkbox,
  FileInput,
  FileDropzone,
  PhoneInput,
  TimePicker,
  MultiSelect,
  Input,
  NumberInput,
  OTPInput,
  PasswordInput,
  Radio,
  RadioGroup,
  SearchInput,
  Select,
  Slider,
  Stack,
  Switch,
  Textarea,
} from "@huzstudio/suna-ui";
import { CheckmarkIcon, SearchIcon } from "@huzstudio/suna-icons";
import { useTheme } from "@huzstudio/suna-themes/react";

export function InputExample() {
  return <Input aria-label="Contact email" type="email" placeholder="team@example.com" />;
}

export function InputSlotsExample() {
  return (
    <Stack gap="sm">
      <Input aria-label="Search" placeholder="Search…" leadingIcon={<SearchIcon />} />
      <Input aria-label="Workspace name" defaultValue="Suna Studio" trailingIcon={<CheckmarkIcon />} />
    </Stack>
  );
}

export function InputDisabledExample() {
  return <Input aria-label="Workspace ID" defaultValue="suna-studio" disabled />;
}

export function TextareaExample() {
  return <Textarea rows={3} aria-label="Note" placeholder="Add a note…" />;
}

export function SelectExample() {
  return (
    <Select
      aria-label="Plan"
      placeholder="Select a plan"
      options={[
        { label: "Free", value: "free" },
        { label: "Pro", value: "pro" },
        { label: "Scale", value: "scale" },
        { label: "Enterprise", value: "enterprise", disabled: true },
      ]}
    />
  );
}

export function CheckboxExample() {
  return <Checkbox label="Send me product updates" />;
}

export function CheckboxStatesExample() {
  return (
    <>
      <Checkbox aria-label="Unchecked" />
      <Checkbox aria-label="Checked" defaultChecked />
      <Checkbox aria-label="Indeterminate" indeterminate />
      <Checkbox aria-label="Disabled" defaultChecked disabled />
    </>
  );
}

export function CheckboxEmphasizedExample() {
  return (
    <>
      <Checkbox emphasized aria-label="Unchecked" />
      <Checkbox emphasized aria-label="Checked" defaultChecked />
      <Checkbox emphasized aria-label="Indeterminate" indeterminate />
      <Checkbox emphasized aria-label="Disabled" defaultChecked disabled />
    </>
  );
}

export function RadioExample() {
  const { resolvedTheme, setTheme } = useTheme();

  return (
    <>
      <Radio
        name="mode"
        value="light"
        label="Light"
        checked={resolvedTheme === "light"}
        onChange={() => setTheme("light")}
      />
      <Radio
        name="mode"
        value="dark"
        label="Dark"
        checked={resolvedTheme === "dark"}
        onChange={() => setTheme("dark")}
      />
    </>
  );
}

export function RadioGroupExample() {
  return (
    <RadioGroup
      name="notification-frequency"
      legend="Email notifications"
      description="Choose how often to receive workspace updates."
      defaultValue="daily"
      style={{ inlineSize: "min(100%, 17.5rem)" }}
      options={[
        { label: "As activity happens", value: "immediate" },
        { label: "Daily summary", value: "daily" },
        { label: "Weekly summary", value: "weekly" },
      ]}
    />
  );
}

export function SwitchExample() {
  return <Switch label="Notifications" defaultChecked />;
}

export function SliderExample() {
  return <Slider aria-label="Volume" min={0} max={100} step={1} defaultValue={60} />;
}

export function NumberInputExample() {
  return <NumberInput aria-label="Seats" min={1} step={1} defaultValue={3} />;
}

export function PasswordInputExample() {
  return (
    <PasswordInput
      aria-label="Password"
      placeholder="Password"
      autoComplete="new-password"
      showPasswordLabel="Show password"
      hidePasswordLabel="Hide password"
    />
  );
}

export function SearchInputExample() {
  return (
    <SearchInput
      searchIcon={<SearchIcon />}
      aria-label="Search components"
      clearLabel="Clear search"
      defaultValue="Button"
    />
  );
}

export function OTPInputExample() {
  return <OTPInput length={6} aria-label="Verification code" />;
}

export function FileInputExample() {
  return <FileInput aria-label="Choose an image" accept="image/*" />;
}

export function PhoneInputExample() {
  return <PhoneInput aria-label="Phone number" name="phone" placeholder="+90 555 010 00 00" />;
}

export function TimePickerExample() {
  return <TimePicker aria-label="Meeting time" name="time" min="09:00" max="18:00" step={900} defaultValue="09:15" />;
}

export function FileDropzoneExample() {
  return <FileDropzone label="Choose or drop PDF files below" name="receipts" accept=".pdf" multiple />;
}

export function MultiSelectExample() {
  return (
    <MultiSelect
      name="cities"
      aria-label="Cities"
      defaultValue={["34", "35"]}
      options={[
        { value: "34", label: "İstanbul" },
        { value: "32", label: "Isparta" },
        { value: "06", label: "Ankara" },
        { value: "35", label: "İzmir" },
      ]}
    />
  );
}

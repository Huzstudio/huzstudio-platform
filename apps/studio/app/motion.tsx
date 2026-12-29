"use client";
import { useEffect, useRef } from "react";
import { usePathname } from "next/navigation";

export function Motion() {
  const path = usePathname();
  useEffect(() => {
    const reduce = matchMedia("(prefers-reduced-motion: reduce)");
    if (reduce.matches) return;
    const observer = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (!entry.isIntersecting) return;
          observer.unobserve(entry.target);
          const el = entry.target;
          if (!el.parentElement || reduce.matches) return;
          const delay =
            Math.min(3, Array.from(el.parentElement!.children).indexOf(el)) *
            65;
          el.animate(
            [
              { opacity: 0, translate: "0 22px" },
              { opacity: 1, translate: "0 0" },
            ],
            {
              duration: 620,
              delay,
              fill: "backwards",
              easing: "cubic-bezier(.2,.78,.22,1)",
            },
          );
        });
      },
      { rootMargin: "0px 0px -3% 0px" },
    );
    document
      .querySelectorAll(
        "main h1,.selection h2,.fan,.posts>a,.tools>div>a,.questions details,.product .stage,.capabilities>*,.reading article>p,.noteArt>*,.reach .wrap>div,.flow>*,.directory>a,.workPhoto,.codeBox,.letter,footer>div",
      )
      .forEach((el) => observer.observe(el));
    return () => observer.disconnect();
  }, [path]);
  return null;
}

export function Orbit() {
  const ref = useRef<SVGSVGElement>(null);
  useEffect(() => {
    const svg = ref.current!,
      curve = svg.querySelector("path")!,
      length = curve.getTotalLength();
    const balls = svg.querySelectorAll("circle");
    const reduce = matchMedia("(prefers-reduced-motion: reduce)");
    let frame = 0;
    function draw() {
      frame = 0;
      const rect = svg.getBoundingClientRect();
      const progress = reduce.matches
        ? 0.5
        : Math.min(
            1,
            Math.max(0, (innerHeight - rect.top) / (innerHeight + rect.height)),
          );
      balls.forEach((ball, i) => {
        const point = curve.getPointAtLength(
          length * (0.08 + i * 0.205 + progress * 0.295),
        );
        ball.setAttribute("cx", String(point.x));
        ball.setAttribute("cy", String(point.y));
      });
    }
    function update() {
      if (!frame) frame = requestAnimationFrame(draw);
    }
    draw();
    window.addEventListener("scroll", update, { passive: true });
    window.addEventListener("resize", update);
    reduce.addEventListener("change", update);
    const resize = new ResizeObserver(update);
    resize.observe(document.body);
    return () => {
      cancelAnimationFrame(frame);
      resize.disconnect();
      window.removeEventListener("scroll", update);
      window.removeEventListener("resize", update);
      reduce.removeEventListener("change", update);
    };
  }, []);
  return (
    <svg ref={ref} aria-hidden="true" viewBox="0 0 600 400" fill="none">
      <path
        d="M-140 335 C180 440 600 106 417 47 S75 487 424 339 Q505 305 551 188"
        stroke="var(--accent)"
        strokeWidth="55"
        strokeLinejoin="round"
        strokeLinecap="round"
      />
      {[0, 1, 2, 3].map((i) => (
        <circle key={i} cx="-100" r="21" fill="white" />
      ))}
    </svg>
  );
}
